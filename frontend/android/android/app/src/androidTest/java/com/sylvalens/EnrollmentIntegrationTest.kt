package com.sylvalens

import android.util.Base64
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import com.sylvalens.keystore.WorkerDeviceModule
import com.facebook.react.bridge.Callback
import com.facebook.react.bridge.BridgeReactContext
import com.facebook.react.bridge.Promise
import com.facebook.react.bridge.PromiseImpl
import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Assume.assumeTrue
import org.junit.Test
import org.junit.runner.RunWith
import java.net.HttpURLConnection
import java.net.URL
import java.io.ByteArrayInputStream
import java.security.KeyStore
import java.security.cert.CertificateFactory
import java.util.UUID
import javax.net.ssl.HttpsURLConnection
import javax.net.ssl.SSLContext
import javax.net.ssl.TrustManagerFactory

@RunWith(AndroidJUnit4::class)
class EnrollmentIntegrationTest {
  @Test
  fun androidKeystoreKeyEnrollsAndSignsServerChallenge() {
    val arguments = InstrumentationRegistry.getArguments()
    val base = arguments.getString("apiBase") ?: ""
    val code = arguments.getString("code") ?: ""
    assumeTrue("Set apiBase and code instrumentation arguments", base.startsWith("https://") && code.matches(Regex("[0-9]{4}")))
    val leaveEnrolled = arguments.getString("leaveAppEnrolled") == "true"
    val context = BridgeReactContext(InstrumentationRegistry.getInstrumentation().targetContext)
    val module = if (leaveEnrolled) WorkerDeviceModule(context)
      else WorkerDeviceModule(context, "farm-test-${UUID.randomUUID()}", "farm-test-${UUID.randomUUID()}")
    if (leaveEnrolled) {
      check(android.os.Build.HARDWARE == "ranchu")
      check(call { module.isEnrolled(it) } == false)
    }
    try {
      fun sign(value: String) = call { module.sign(value, it) } as String
      val publicKey = call { module.getPublicKey(it) } as String
      val enrollment = post(base, "/api/auth/worker/enroll", JSONObject()
        .put("code", code).put("publicKey", publicKey).put("signature", sign("sylvalens-enrollment-v1:$code")))
      assertEquals(200, enrollment.first)
      val id = enrollment.second.getInt("deviceKeyId")
      call { module.saveEnrollment(id, it) }
      assertEquals(true, call { module.isEnrolled(it) })
      val challenge = post(base, "/api/auth/worker/test/challenge", JSONObject().put("deviceKeyId", id))
      assertEquals(200, challenge.first)
      val verify = JSONObject().put("challengeId", challenge.second.getString("id"))
        .put("signature", sign(challenge.second.getString("nonce")))
      assertEquals(200, post(base, "/api/auth/worker/test/verify", verify).first)
      assertEquals(401, post(base, "/api/auth/worker/test/verify", verify).first)
      val another = post(base, "/api/auth/worker/test/challenge", JSONObject().put("deviceKeyId", id))
      assertEquals(200, another.first)
      val tampered = JSONObject().put("challengeId", another.second.getString("id"))
        .put("signature", sign(another.second.getString("nonce") + "tampered"))
      assertEquals(401, post(base, "/api/auth/worker/test/verify", tampered).first)
    } finally {
      if (!leaveEnrolled) {
        call { module.resetEnrollment(it) }
        assertEquals(false, call { module.isEnrolled(it) })
      }
    }
  }

  private fun call(method: (Promise) -> Unit): Any? {
    var completed = false
    var result: Any? = null
    val promise = PromiseImpl(
      Callback { args -> result = args.firstOrNull(); completed = true },
      Callback { args -> throw AssertionError("Native module rejected: ${args.firstOrNull()}") },
    )
    method(promise)
    check(completed)
    return result
  }

  private fun post(base: String, path: String, body: JSONObject): Pair<Int, JSONObject> {
    val connection = URL(base.trimEnd('/') + path).openConnection() as HttpURLConnection
    return try {
      val certificate = InstrumentationRegistry.getArguments().getString("testCertificate")
      if (certificate != null && connection is HttpsURLConnection) {
        val cert = CertificateFactory.getInstance("X.509")
          .generateCertificate(ByteArrayInputStream(Base64.decode(certificate, Base64.DEFAULT)))
        val trustStore = KeyStore.getInstance(KeyStore.getDefaultType()).apply {
          load(null)
          setCertificateEntry("test", cert)
        }
        val trustManagers = TrustManagerFactory.getInstance(TrustManagerFactory.getDefaultAlgorithm()).apply {
          init(trustStore)
        }
        connection.sslSocketFactory = SSLContext.getInstance("TLS").apply {
          init(null, trustManagers.trustManagers, null)
        }.socketFactory
      }
      connection.requestMethod = "POST"
      connection.doOutput = true
      connection.setRequestProperty("Content-Type", "application/json")
      connection.outputStream.use { it.write(body.toString().toByteArray(Charsets.UTF_8)) }
      val status = connection.responseCode
      val content = (if (status < 400) connection.inputStream else connection.errorStream)
        ?.bufferedReader()?.use { it.readText() }.orEmpty()
      status to if (content.isBlank()) JSONObject() else JSONObject(content)
    } finally {
      connection.disconnect()
    }
  }
}
