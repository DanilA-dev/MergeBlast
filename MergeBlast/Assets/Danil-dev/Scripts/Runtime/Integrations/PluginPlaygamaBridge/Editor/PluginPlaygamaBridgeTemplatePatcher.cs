#if UNITY_EDITOR && D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace D_Dev.PluginPlaygamaBridge.Editor
{
    public class PluginPlaygamaBridgeTemplatePatcher : IPreprocessBuildWithReport
    {
        #region Fields

        private const string WEBGL_TEMPLATE = "PROJECT:Bridge";
        private const string INDEX_PATH = "Assets/WebGLTemplates/Bridge/index.html";
        private const string MARKER = "d-dev-touch-fix";
        private const string LOG_PREFIX = "[PluginPlaygamaBridge]";

        private const string STYLE_BLOCK =
            "  <style id=\"" + MARKER + "\">\n" +
            "    html, body { overscroll-behavior: none; }\n" +
            "    #canvas { touch-action: none; }\n" +
            "  </style>\n";

        private const string SCRIPT_BLOCK =
            "  <script id=\"" + MARKER + "-script\">\n" +
            "    (function () {\n" +
            "      const blockGesture = e => e.preventDefault();\n" +
            "      const gameCanvas = document.querySelector('#canvas');\n" +
            "      if (gameCanvas) gameCanvas.addEventListener('touchmove', blockGesture, { passive: false });\n" +
            "      document.addEventListener('gesturestart', blockGesture, { passive: false });\n" +
            "      document.addEventListener('gesturechange', blockGesture, { passive: false });\n" +
            "    })();\n" +
            "  </script>\n";

        #endregion

        #region Properties

        public int callbackOrder => 0;

        #endregion

        #region IPreprocessBuildWithReport

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL || PlayerSettings.WebGL.template != WEBGL_TEMPLATE)
                return;

            Patch();
        }

        #endregion

        #region Public

        [MenuItem("Tools/D_Dev/SDK/Playgama Bridge/Patch WebGL Template")]
        public static void Patch()
        {
            if (!File.Exists(INDEX_PATH))
            {
                Debug.LogWarning($"{LOG_PREFIX} WebGL template index not found: {INDEX_PATH}");
                return;
            }

            var html = File.ReadAllText(INDEX_PATH);
            if (html.Contains(MARKER))
                return;

            var headIndex = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            var bodyIndex = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
            if (headIndex < 0 || bodyIndex < 0)
            {
                Debug.LogWarning($"{LOG_PREFIX} Unable to patch {INDEX_PATH}: </head> or </body> not found");
                return;
            }

            html = html.Insert(bodyIndex, SCRIPT_BLOCK).Insert(headIndex, STYLE_BLOCK);
            File.WriteAllText(INDEX_PATH, html);
            AssetDatabase.ImportAsset(INDEX_PATH);
            Debug.Log($"{LOG_PREFIX} Mobile touch fix injected into {INDEX_PATH}");
        }

        #endregion
    }
}
#endif
