#if UNITY_EDITOR && D_DEV_YG2
using System.IO;
using System.Text;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;
using YG;

namespace D_Dev.PluginYG2.Editor
{
    public class PluginYG2LinkerProcessor : IUnityLinkerProcessor
    {
        #region Fields

        private const string LINK_FILE_NAME = "D_Dev.PluginYG2.link.xml";

        private static readonly string[] INIT_ATTRIBUTES =
        {
            "InitYG_0Attribute",
            "InitYG_1Attribute",
            "InitYG_2Attribute",
            "InitYGAttribute",
            "StartYGAttribute"
        };

        #endregion

        #region Properties

        public int callbackOrder => 0;

        #endregion

        #region Public

        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            var path = Path.Combine(data.inputDirectory, LINK_FILE_NAME);
            File.WriteAllText(path, BuildLinkXml());
            return path;
        }

        #endregion

        #region Private

        private static string BuildLinkXml()
        {
            var type = typeof(YG2);
            var xml = new StringBuilder();

            xml.AppendLine("<linker>");
            xml.AppendLine($"  <assembly fullname=\"{type.Assembly.GetName().Name}\">");
            AppendType(xml, type.FullName);

            foreach (var attribute in INIT_ATTRIBUTES)
                AppendType(xml, $"{type.FullName}/{attribute}");

            xml.AppendLine("  </assembly>");
            xml.AppendLine("</linker>");
            return xml.ToString();
        }

        private static void AppendType(StringBuilder xml, string typeName)
            => xml.AppendLine($"    <type fullname=\"{typeName}\" preserve=\"all\" />");

        #endregion
    }
}
#endif
