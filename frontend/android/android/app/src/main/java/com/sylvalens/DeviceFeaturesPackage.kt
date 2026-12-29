package com.sylvalens

import com.sylvalens.camera.QrScannerModule
import com.sylvalens.keystore.WorkerDeviceModule
import com.sylvalens.location.LocationCaptureModule
import com.facebook.react.ReactPackage
import com.facebook.react.bridge.NativeModule
import com.facebook.react.bridge.ReactApplicationContext
import com.facebook.react.uimanager.ViewManager

class DeviceFeaturesPackage : ReactPackage {
  override fun createNativeModules(context: ReactApplicationContext): List<NativeModule> =
    listOf(WorkerDeviceModule(context), QrScannerModule(context), LocationCaptureModule(context))

  override fun createViewManagers(context: ReactApplicationContext): List<ViewManager<*, *>> = emptyList()
}
