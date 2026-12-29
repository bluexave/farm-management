package com.sylvalens.keystore

object SignatureEncoding {
  fun derToP1363(der: ByteArray): ByteArray {
    require(der.size >= 8 && der[0] == 0x30.toByte() && der[1].toInt() == der.size - 2)
    var offset = 2
    val output = ByteArray(64)
    for (part in 0..1) {
      require(der[offset++] == 0x02.toByte())
      val size = der[offset++].toInt() and 0xff
      require(size in 1..33 && offset + size <= der.size)
      val skip = if (size == 33) 1 else 0
      if (skip == 1) require(der[offset] == 0.toByte())
      System.arraycopy(der, offset + skip, output, part * 32 + 32 - (size - skip), size - skip)
      offset += size
    }
    require(offset == der.size)
    return output
  }
}
