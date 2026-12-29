package com.sylvalens.location

import android.Manifest
import android.annotation.SuppressLint
import android.content.Context
import android.content.pm.PackageManager
import android.location.GnssStatus
import android.location.Location
import android.location.LocationListener
import android.location.LocationManager
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.os.SystemClock
import android.view.WindowManager
import com.facebook.react.bridge.Arguments
import com.facebook.react.bridge.Promise
import com.facebook.react.bridge.ReactApplicationContext
import com.facebook.react.bridge.ReactContextBaseJavaModule
import com.facebook.react.bridge.ReactMethod

/** Streams raw GPS readings; filtering and averaging happen in TypeScript. */
class LocationCaptureModule(private val context: ReactApplicationContext) :
  ReactContextBaseJavaModule(context) {
  private val manager = context.getSystemService(Context.LOCATION_SERVICE) as LocationManager
  private val handler = Handler(Looper.getMainLooper())
  private var satellites = 0

  private val listener = object : LocationListener {
    override fun onLocationChanged(location: Location) = emit(location)

    // Android below API 30 has no default implementations for these.
    override fun onProviderEnabled(provider: String) {}

    override fun onProviderDisabled(provider: String) {
      context.emitDeviceEvent("gpsDisabled", null)
    }

    @Deprecated("Deprecated in Java")
    override fun onStatusChanged(provider: String?, status: Int, extras: Bundle?) {}
  }

  private val satelliteCallback = object : GnssStatus.Callback() {
    override fun onSatelliteStatusChanged(status: GnssStatus) {
      satellites = (0 until status.satelliteCount).count { status.usedInFix(it) }
    }
  }

  override fun getName() = "LocationCapture"

  @SuppressLint("MissingPermission")
  @ReactMethod
  fun start(promise: Promise) {
    if (context.checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION) != PackageManager.PERMISSION_GRANTED) {
      promise.reject("NO_PERMISSION", "Precise location permission is required.")
      return
    }
    if (!manager.allProviders.contains(LocationManager.GPS_PROVIDER) ||
      !manager.isProviderEnabled(LocationManager.GPS_PROVIDER)
    ) {
      promise.reject("GPS_OFF", "GPS is off. Turn on location in the phone settings.")
      return
    }
    handler.post {
      try {
        remove()
        satellites = 0
        // Interval 0 asks for every fix, so none are dropped for arriving slightly early.
        manager.requestLocationUpdates(LocationManager.GPS_PROVIDER, 0L, 0f, listener, Looper.getMainLooper())
        @Suppress("DEPRECATION")
        manager.registerGnssStatusCallback(satelliteCallback, handler)
        keepScreenOn(true)
        promise.resolve(null)
      } catch (error: Exception) {
        remove()
        promise.reject("GPS_ERROR", "Could not start GPS.", error)
      }
    }
  }

  @ReactMethod
  fun stop(promise: Promise) {
    handler.post {
      remove()
      promise.resolve(null)
    }
  }

  override fun invalidate() {
    handler.post { remove() }
    super.invalidate()
  }

  private fun remove() {
    manager.removeUpdates(listener)
    manager.unregisterGnssStatusCallback(satelliteCallback)
    keepScreenOn(false)
  }

  private fun keepScreenOn(on: Boolean) {
    val window = context.currentActivity?.window ?: return
    if (on) window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
    else window.clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
  }

  private fun emit(location: Location) {
    @Suppress("DEPRECATION")
    val mocked = if (Build.VERSION.SDK_INT >= 31) location.isMock else location.isFromMockProvider
    context.emitDeviceEvent("gpsSample", Arguments.createMap().apply {
      putDouble("latitude", location.latitude)
      putDouble("longitude", location.longitude)
      if (location.hasAccuracy()) putDouble("accuracyM", location.accuracy.toDouble()) else putNull("accuracyM")
      if (location.hasSpeed()) putDouble("speedMps", location.speed.toDouble()) else putNull("speedMps")
      putDouble("timeMs", location.elapsedRealtimeNanos / 1e6)
      putDouble("ageMs", (SystemClock.elapsedRealtimeNanos() - location.elapsedRealtimeNanos) / 1e6)
      putBoolean("mocked", mocked)
      putInt("satellites", satellites)
    })
  }
}
