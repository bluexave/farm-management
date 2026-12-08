package com.farmworker

import android.app.Activity
import android.content.Intent
import android.security.keystore.KeyGenParameterSpec
import android.security.keystore.KeyProperties
import android.util.Base64
import com.facebook.react.bridge.BaseActivityEventListener
import com.facebook.react.bridge.Promise
import com.facebook.react.bridge.ReactApplicationContext
import com.facebook.react.bridge.ReactContextBaseJavaModule
import com.facebook.react.bridge.ReactMethod
import com.google.zxing.integration.android.IntentIntegrator
import java.security.KeyPairGenerator
import java.security.KeyStore
import java.security.MessageDigest
import java.security.Signature
import java.security.spec.ECGenParameterSpec

class WorkerDeviceModule(
  private val context: ReactApplicationContext,
  private val alias: String = "farm-worker-device",
  preferencesName: String = "farm-worker",
) : ReactContextBaseJavaModule(context) {
  private val preferences = context.getSharedPreferences(preferencesName, 0)
  private var scanPromise: Promise? = null

  init {
    context.addActivityEventListener(object : BaseActivityEventListener() {
      override fun onActivityResult(activity: Activity, requestCode: Int, resultCode: Int, data: Intent?) {
        val result = IntentIntegrator.parseActivityResult(requestCode, resultCode, data) ?: return
        val promise = scanPromise ?: return
        scanPromise = null
        if (result.contents == null) promise.reject("SCAN_CANCELLED", "QR scan cancelled.")
        else promise.resolve(result.contents)
      }
    })
  }

  override fun getName() = "WorkerDevice"

  private fun keyStore(): KeyStore = KeyStore.getInstance("AndroidKeyStore").apply { load(null) }

  private fun ensureKey(): KeyStore {
    val store = keyStore()
    if (!store.containsAlias(alias)) {
      val generator = KeyPairGenerator.getInstance(KeyProperties.KEY_ALGORITHM_EC, "AndroidKeyStore")
      generator.initialize(
        KeyGenParameterSpec.Builder(alias, KeyProperties.PURPOSE_SIGN or KeyProperties.PURPOSE_VERIFY)
          .setAlgorithmParameterSpec(ECGenParameterSpec("secp256r1"))
          .setDigests(KeyProperties.DIGEST_SHA256)
          .build()
      )
      generator.generateKeyPair()
    }
    return store
  }

  @ReactMethod
  fun scan(promise: Promise) {
    val activity = context.currentActivity
    if (activity == null || scanPromise != null) {
      promise.reject("SCAN_UNAVAILABLE", "Camera is not available.")
      return
    }
    scanPromise = promise
    try {
      IntentIntegrator(activity).setDesiredBarcodeFormats(IntentIntegrator.QR_CODE)
        .setPrompt("Scan the trusted backoffice QR code").initiateScan()
    } catch (error: Exception) {
      scanPromise = null
      promise.reject("SCAN_FAILED", "Could not open the QR scanner.", error)
    }
  }

  @ReactMethod
  fun getPublicKey(promise: Promise) {
    try {
      val encoded = ensureKey().getCertificate(alias).publicKey.encoded
      promise.resolve(Base64.encodeToString(encoded, Base64.NO_WRAP))
    } catch (error: Exception) {
      promise.reject("KEY_ERROR", "Could not create the device key.", error)
    }
  }

  @ReactMethod
  fun sign(payload: String, promise: Promise) {
    try {
      val key = ensureKey().getKey(alias, null)
      val signer = Signature.getInstance("SHA256withECDSA")
      signer.initSign(key as java.security.PrivateKey)
      signer.update(payload.toByteArray(Charsets.UTF_8))
      promise.resolve(Base64.encodeToString(SignatureEncoding.derToP1363(signer.sign()), Base64.NO_WRAP))
    } catch (error: Exception) {
      promise.reject("SIGN_ERROR", "Could not sign with the device key.", error)
    }
  }

  @ReactMethod
  fun fingerprint(promise: Promise) {
    try {
      val publicKey = ensureKey().getCertificate(alias).publicKey.encoded
      val digest = MessageDigest.getInstance("SHA-256").digest(publicKey)
      promise.resolve(digest.joinToString("") { "%02X".format(it.toInt() and 0xff) })
    } catch (error: Exception) {
      promise.reject("KEY_ERROR", "Could not read the device fingerprint.", error)
    }
  }

  @ReactMethod
  fun isEnrolled(promise: Promise) {
    try {
      promise.resolve(preferences.getInt("deviceKeyId", 0) > 0 && keyStore().containsAlias(alias))
    } catch (error: Exception) {
      promise.reject("KEY_ERROR", "Could not read enrollment state.", error)
    }
  }

  @ReactMethod
  fun saveEnrollment(deviceKeyId: Int, promise: Promise) {
    try {
      require(deviceKeyId > 0 && keyStore().containsAlias(alias))
      check(preferences.edit().putInt("deviceKeyId", deviceKeyId).commit())
      promise.resolve(null)
    } catch (error: Exception) {
      promise.reject("SAVE_ERROR", "Could not save enrollment state. Contact admin to restart enrollment.", error)
    }
  }

  @ReactMethod
  fun resetEnrollment(promise: Promise) {
    try {
      check(preferences.edit().clear().commit())
      keyStore().deleteEntry(alias)
      promise.resolve(null)
    } catch (error: Exception) {
      promise.reject("RESET_ERROR", "Could not reset the device. Contact admin.", error)
    }
  }
}
