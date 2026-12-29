package com.sylvalens.camera

import android.app.Activity
import android.content.Intent
import com.facebook.react.bridge.BaseActivityEventListener
import com.facebook.react.bridge.Promise
import com.facebook.react.bridge.ReactApplicationContext
import com.facebook.react.bridge.ReactContextBaseJavaModule
import com.facebook.react.bridge.ReactMethod
import com.google.zxing.integration.android.IntentIntegrator

class QrScannerModule(private val context: ReactApplicationContext) : ReactContextBaseJavaModule(context) {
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

  override fun getName() = "QrScanner"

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
}
