using System;
using UnityEngine;

namespace KidzDev.Unity.Notifications
{
    internal static class NotificationEnvelopeCodec
    {
        public static string Encode(string key, string data)
        {
            var envelope = new NotificationEnvelope { k = key, d = data ?? string.Empty };
            return JsonUtility.ToJson(envelope);
        }

        public static bool TryDecode(string payload, out string key, out string data)
        {
            key = null;
            data = null;
            if (string.IsNullOrEmpty(payload))
                return false;

            try
            {
                var envelope = JsonUtility.FromJson<NotificationEnvelope>(payload);
                if (envelope == null || string.IsNullOrEmpty(envelope.k))
                    return false;

                key = envelope.k;
                data = envelope.d;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
