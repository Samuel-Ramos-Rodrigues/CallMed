package com.callmed.app

import android.Manifest
import androidx.test.core.app.ActivityScenario
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import kotlinx.coroutines.*
import org.junit.Assert.*
import org.junit.Test
import org.junit.runner.RunWith
import org.webrtc.SurfaceViewRenderer

@RunWith(AndroidJUnit4::class)
class TeleCameraDeviceTest {
    @Test fun roomStartsCameraAndCanBeReopened() {
        val instrumentation = InstrumentationRegistry.getInstrumentation()
        val context = instrumentation.targetContext
        for (permission in listOf(Manifest.permission.CAMERA, Manifest.permission.RECORD_AUDIO)) {
            instrumentation.uiAutomation.grantRuntimePermission(context.packageName, permission)
        }
        val store = object : TokenStore {
            override fun read() = Session("local", "local", Long.MAX_VALUE)
            override fun save(session: Session) {}
            override fun clear() {}
        }
        val awaitingSignal = CompletableDeferred<Unit>()
        val releaseSignal = java.util.concurrent.CountDownLatch(1)
        val api = CallMedApi(store, ApiTransport { request ->
            if (request.url.endsWith("/sinais") && awaitingSignal.complete(Unit)) {
                check(releaseSignal.await(30, java.util.concurrent.TimeUnit.SECONDS))
            }
            val body = when {
                request.url.endsWith("/config") -> """{"iceServers":[]}"""
                request.url.endsWith("/presenca/entrar") -> """{"sessaoId":"teste"}"""
                request.url.contains("/sinais?") -> "[]"
                else -> "{}"
            }
            ApiResponse(200, body.toByteArray())
        }, "https://callmed.invalid")
        ActivityScenario.launch(MainActivity::class.java).use {
            runBlocking {
                withContext(Dispatchers.Main) {
                    val mediaScope=CoroutineScope(SupervisorJob()+Dispatchers.Main)
                    var active=false
                    var status=""
                    val tele=NativeTele(context,api,1,mediaScope,{status=it},{active=it})
                    try {
                        val cancelled = launch { tele.start() }
                        withTimeout(45_000) { awaitingSignal.await() }
                        tele.stop(false)
                        releaseSignal.countDown()
                        cancelled.join()
                        assertFalse("O retorno tardio da sala reativou a chamada", active)
                        repeat(2) {
                            withTimeout(30_000) { tele.start() }
                            assertTrue(status,active)
                            val local=tele.renderer(true)
                            val remote=tele.renderer(false)
                            assertTrue(local is SurfaceViewRenderer)
                            assertTrue(remote is SurfaceViewRenderer)
                            tele.microphone(false); tele.camera(false)
                            tele.microphone(true); tele.camera(true)
                            tele.stop(false)
                            tele.releaseRenderer(local,true)
                            tele.releaseRenderer(remote,false)
                            assertFalse(active)
                        }
                    } finally { releaseSignal.countDown();tele.release();mediaScope.cancel() }
                }
            }
        }
    }
}
