#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace VillaDelChef.Tests
{
    [Category("RadioElquiNetworkQA")]
    public sealed class RadioElquiNetworkProbeTests
    {
        [UnityTest]
        public IEnumerator HttpsExample_Responde()
        {
            using (var request = UnityWebRequest.Get("https://example.com/"))
            {
                request.timeout = 15;
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                float deadline = Time.realtimeSinceStartup + 20f;
                while (!operation.isDone && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!operation.isDone) request.Abort();
                Debug.Log("[RadioElquiProbe] example done=" + operation.isDone + " result=" +
                          request.result + " code=" + request.responseCode + " error=" + request.error);
                Assert.That(operation.isDone, Is.True, "HTTPS example.com quedo colgado");
                Assert.That(request.result, Is.EqualTo(UnityWebRequest.Result.Success));
            }
        }

        [UnityTest]
        public IEnumerator AudiusStream_DescargaCompletaBuffer()
        {
            using (var request = UnityWebRequest.Get("https://api.audius.co/v1/tracks/gYr99/stream"))
            {
                request.timeout = 45;
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                float deadline = Time.realtimeSinceStartup + 50f;
                while (!operation.isDone && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!operation.isDone) request.Abort();
                int bytes = request.downloadHandler != null && request.downloadHandler.data != null
                    ? request.downloadHandler.data.Length : 0;
                Debug.Log("[RadioElquiProbe] audius full done=" + operation.isDone + " result=" +
                          request.result + " code=" + request.responseCode + " error=" + request.error +
                          " type=" + request.GetResponseHeader("Content-Type") + " bytes=" + bytes);
                Assert.That(operation.isDone, Is.True, "Audius full quedo colgado");
                Assert.That(bytes, Is.GreaterThan(1000));
            }
        }

        [UnityTest]
        public IEnumerator AudiusStream_RespondeCabeceras()
        {
            using (var request = UnityWebRequest.Get("https://api.audius.co/v1/tracks/gYr99/stream"))
            {
                request.timeout = 15;
                request.SetRequestHeader("Range", "bytes=0-15");
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                float deadline = Time.realtimeSinceStartup + 20f;
                while (!operation.isDone && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!operation.isDone) request.Abort();
                Debug.Log("[RadioElquiProbe] audius done=" + operation.isDone + " result=" +
                          request.result + " code=" + request.responseCode + " error=" + request.error +
                          " type=" + request.GetResponseHeader("Content-Type") + " bytes=" +
                          (request.downloadHandler != null ? request.downloadHandler.data.Length : 0));
                Assert.That(operation.isDone, Is.True, "Audius stream quedo colgado");
                Assert.That(request.responseCode, Is.EqualTo(206).Or.EqualTo(200));
            }
        }
    }
}
#endif
