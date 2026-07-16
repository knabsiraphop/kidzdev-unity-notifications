using UnityEditor;
using UnityEngine;

namespace KidzDev.Unity.Notifications.Editor
{
    [CustomEditor(typeof(NotificationsConfigAsset))]
    public sealed class NotificationsConfigAssetEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Icon ids must be registered under Project Settings > Mobile Notifications > Notification Icons " +
                "before Android will show them. The fields above only reference already-registered ids.",
                MessageType.Info);

            if (GUILayout.Button("Open Mobile Notifications Settings"))
                SettingsService.OpenProjectSettings("Project/Mobile Notifications");
        }
    }
}
