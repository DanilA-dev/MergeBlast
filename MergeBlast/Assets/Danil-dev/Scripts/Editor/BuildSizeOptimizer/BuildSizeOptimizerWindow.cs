using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace D_Dev.BuildSizeOptimizer
{
    public class BuildSizeOptimizerWindow : EditorWindow
    {
        #region Fields

        private const string CONFIG_PREF_KEY = "D_Dev.BuildSizeOptimizer.Config";
        private const string WINDOW_ICON = "d_Package Manager";
        private const float HEADER_HEIGHT = 58f;
        private const float TILE_HEIGHT = 56f;
        private const float GROUP_HEADER_HEIGHT = 26f;
        private const float ROW_HEIGHT = 38f;
        private const float STRIPE_WIDTH = 4f;
        private const int PADDING = 8;

        private static readonly Dictionary<ChangeCategory, Color> CATEGORY_COLORS = new()
        {
            { ChangeCategory.ProjectSettings, new Color(0.62f, 0.45f, 0.95f) },
            { ChangeCategory.SpriteAtlases, new Color(0.25f, 0.78f, 0.75f) },
            { ChangeCategory.Textures, new Color(0.35f, 0.6f, 1f) },
            { ChangeCategory.Audio, new Color(1f, 0.62f, 0.25f) },
            { ChangeCategory.Models, new Color(0.45f, 0.82f, 0.4f) }
        };

        private static readonly Dictionary<ChangeCategory, string> CATEGORY_ICONS = new()
        {
            { ChangeCategory.ProjectSettings, "d_Settings" },
            { ChangeCategory.SpriteAtlases, "d_SpriteAtlas Icon" },
            { ChangeCategory.Textures, "d_Texture Icon" },
            { ChangeCategory.Audio, "d_AudioClip Icon" },
            { ChangeCategory.Models, "d_Mesh Icon" }
        };

        private static readonly Dictionary<string, Texture> ICON_CACHE = new();

        private BuildSizeOptimizerConfig _config;
        private List<PlannedChange> _changes;
        private readonly Dictionary<ChangeCategory, bool> _enabledCategories = new();
        private readonly Dictionary<ChangeCategory, bool> _foldouts = new();
        private Vector2 _scroll;
        private string _filter = string.Empty;
        private int _dependencyCount;
        private string _status = "Assign a config and press Analyze.";
        private bool _isStatusSuccess = true;

        private GUIStyle _contentStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _subtitleStyle;
        private GUIStyle _tileCountStyle;
        private GUIStyle _tileLabelStyle;
        private GUIStyle _groupLabelStyle;
        private GUIStyle _rowNameStyle;
        private GUIStyle _rowFolderStyle;
        private GUIStyle _rowDescriptionStyle;
        private GUIStyle _statusStyle;
        private GUIStyle _statusRightStyle;
        private GUIStyle _emptyStyle;
        private GUIStyle _bigButtonStyle;

        #endregion

        #region Properties

        private static bool IsDark => EditorGUIUtility.isProSkin;
        private static Color HeaderColor => IsDark ? new Color(0.13f, 0.13f, 0.15f) : new Color(0.78f, 0.78f, 0.8f);
        private static Color CardColor => IsDark ? new Color(0.19f, 0.19f, 0.21f) : new Color(0.86f, 0.86f, 0.87f);
        private static Color RowColor => IsDark ? new Color(0.21f, 0.21f, 0.23f) : new Color(0.9f, 0.9f, 0.91f);
        private static Color RowAltColor => IsDark ? new Color(0.235f, 0.235f, 0.255f) : new Color(0.94f, 0.94f, 0.95f);
        private static Color HoverColor => IsDark ? new Color(1f, 1f, 1f, 0.05f) : new Color(0f, 0f, 0f, 0.05f);
        private static Color MutedTextColor => IsDark ? new Color(0.6f, 0.6f, 0.63f) : new Color(0.38f, 0.38f, 0.4f);
        private static Color DisabledColor => IsDark ? new Color(0.35f, 0.35f, 0.37f) : new Color(0.6f, 0.6f, 0.62f);
        private static Color SuccessColor => new(0.4f, 0.85f, 0.45f);
        private static Color WarningColor => new(1f, 0.7f, 0.3f);

        #endregion

        #region Static

        [MenuItem("Tools/D_Dev/Utility/Build Size Optimizer")]
        public static void ShowWindow()
        {
            var window = GetWindow<BuildSizeOptimizerWindow>();
            window.titleContent = new GUIContent("Build Size Optimizer", GetIcon(WINDOW_ICON));
            window.minSize = new Vector2(560, 480);
        }

        #endregion

        #region Unity

        private void OnEnable()
        {
            var path = EditorPrefs.GetString(CONFIG_PREF_KEY, string.Empty);
            if (!string.IsNullOrEmpty(path))
                _config = AssetDatabase.LoadAssetAtPath<BuildSizeOptimizerConfig>(path);

            foreach (ChangeCategory category in Enum.GetValues(typeof(ChangeCategory)))
            {
                _enabledCategories[category] = true;
                _foldouts[category] = false;
            }

            wantsMouseMove = true;
        }

        private void OnGUI()
        {
            InitStyles();
            DrawHeader();

            GUILayout.BeginVertical(_contentStyle);
            DrawConfigCard();
            GUILayout.Space(PADDING);

            if (_config != null)
            {
                DrawTiles();
                GUILayout.Space(PADDING);
                DrawActions();
                GUILayout.Space(PADDING);
                DrawChanges();
            }
            else
            {
                GUILayout.FlexibleSpace();
            }

            GUILayout.EndVertical();
            DrawStatusBar();

            if (Event.current.type == EventType.MouseMove)
                Repaint();
        }

        #endregion

        #region Drawing

        private void DrawHeader()
        {
            var rect = GUILayoutUtility.GetRect(0, HEADER_HEIGHT, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, HeaderColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), CATEGORY_COLORS[ChangeCategory.Textures]);

            var iconRect = new Rect(rect.x + 14f, rect.y + (rect.height - 30f) * 0.5f, 30f, 30f);
            DrawIcon(iconRect, WINDOW_ICON, Color.white);

            var textX = iconRect.xMax + 10f;
            GUI.Label(new Rect(textX, rect.y + 9f, rect.width - textX, 22f), "Build Size Optimizer", _titleStyle);
            GUI.Label(new Rect(textX, rect.y + 31f, rect.width - textX, 18f), "Applies import rules to everything that ends up in the build", _subtitleStyle);
        }

        private void DrawConfigCard()
        {
            var rect = EditorGUILayout.BeginVertical();
            EditorGUI.DrawRect(rect, CardColor);
            GUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(8);

            EditorGUI.BeginChangeCheck();
            _config = (BuildSizeOptimizerConfig)EditorGUILayout.ObjectField(GUIContent.none, _config, typeof(BuildSizeOptimizerConfig), false, GUILayout.Height(20));
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(CONFIG_PREF_KEY, _config != null ? AssetDatabase.GetAssetPath(_config) : string.Empty);
                _changes = null;
            }

            using (new EditorGUI.DisabledScope(_config == null))
            {
                if (GUILayout.Button(new GUIContent(GetIcon("d_UnityEditor.InspectorWindow")), GUILayout.Width(28), GUILayout.Height(20)))
                    Selection.activeObject = _config;
            }

            if (GUILayout.Button(new GUIContent(" New", GetIcon("d_Toolbar Plus")), GUILayout.Width(62), GUILayout.Height(20)))
                CreateConfig();

            GUILayout.Space(8);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(10);

            GUILayout.Label(_config == null
                ? "No config assigned. Create one or drag an existing asset."
                : $"Platform: {_config.Platform}    Atlases: {_config.SpriteAtlasRules.Count}    Textures: {_config.TextureRules.Count}    Audio: {_config.AudioRules.Count}    Models: {_config.ModelRules.Count}", _rowFolderStyle);

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(6);
            EditorGUILayout.EndVertical();
        }

        private void DrawTiles()
        {
            EditorGUILayout.BeginHorizontal();

            var categories = (ChangeCategory[])Enum.GetValues(typeof(ChangeCategory));
            for (int i = 0; i < categories.Length; i++)
            {
                var rect = GUILayoutUtility.GetRect(60f, TILE_HEIGHT, GUILayout.ExpandWidth(true));
                DrawTile(rect, categories[i]);

                if (i < categories.Length - 1)
                    GUILayout.Space(6);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTile(Rect rect, ChangeCategory category)
        {
            var color = CATEGORY_COLORS[category];
            bool isEnabled = _enabledCategories[category];
            int count = _changes?.Count(c => c.Category == category) ?? 0;

            EditorGUI.DrawRect(rect, CardColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 3f), isEnabled ? color : DisabledColor);

            if (rect.Contains(Event.current.mousePosition))
                EditorGUI.DrawRect(rect, HoverColor);

            DrawIcon(new Rect(rect.x + 8f, rect.y + 10f, 16f, 16f), CATEGORY_ICONS[category], isEnabled ? Color.white : new Color(1f, 1f, 1f, 0.35f));

            _tileCountStyle.normal.textColor = !isEnabled ? DisabledColor : count > 0 ? color : MutedTextColor;
            GUI.Label(new Rect(rect.x + 28f, rect.y + 5f, rect.width - 34f, 26f), _changes == null ? "–" : count.ToString(), _tileCountStyle);
            GUI.Label(new Rect(rect.x + 4f, rect.y + 32f, rect.width - 8f, 18f), isEnabled ? Nicify(category) : "Skipped", _tileLabelStyle);

            if (IsClicked(rect))
                _enabledCategories[category] = !isEnabled;
        }

        private void DrawActions()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button(new GUIContent("  Analyze", GetIcon("d_Search Icon")), _bigButtonStyle, GUILayout.Height(32)))
                Analyze();

            GUILayout.Space(6);

            int selectedCount = _changes?.Count(c => _enabledCategories[c.Category]) ?? 0;
            using (new EditorGUI.DisabledScope(selectedCount == 0))
            {
                var previous = GUI.backgroundColor;
                if (selectedCount > 0)
                    GUI.backgroundColor = SuccessColor;

                if (GUILayout.Button(new GUIContent($"  Apply {selectedCount} Changes", GetIcon("d_SaveAs")), _bigButtonStyle, GUILayout.Height(32)))
                    ApplySelected();

                GUI.backgroundColor = previous;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawChanges()
        {
            if (_changes == null)
            {
                DrawEmptyState("d_Search Icon", "Press Analyze to collect build dependencies and preview changes.");
                return;
            }

            if (_changes.Count == 0)
            {
                DrawEmptyState("d_Valid", "Everything already matches the rules.");
                return;
            }

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            _filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField);

            if (GUILayout.Button("Expand All", EditorStyles.toolbarButton, GUILayout.Width(74)))
                SetAllFoldouts(true);

            if (GUILayout.Button("Collapse All", EditorStyles.toolbarButton, GUILayout.Width(80)))
                SetAllFoldouts(false);

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            foreach (var group in _changes.GroupBy(c => c.Category))
            {
                var items = group.Where(MatchesFilter).ToList();
                if (items.Count == 0)
                    continue;

                DrawGroupHeader(group.Key, items.Count);

                if (_foldouts[group.Key])
                {
                    for (int i = 0; i < items.Count; i++)
                        DrawRow(items[i], i, group.Key);
                }

                GUILayout.Space(4);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawGroupHeader(ChangeCategory category, int count)
        {
            var rect = GUILayoutUtility.GetRect(0, GROUP_HEADER_HEIGHT, GUILayout.ExpandWidth(true));
            var color = CATEGORY_COLORS[category];
            bool isEnabled = _enabledCategories[category];

            EditorGUI.DrawRect(rect, CardColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, STRIPE_WIDTH, rect.height), isEnabled ? color : DisabledColor);

            if (rect.Contains(Event.current.mousePosition))
                EditorGUI.DrawRect(rect, HoverColor);

            DrawIcon(new Rect(rect.x + 10f, rect.y + 7f, 12f, 12f), _foldouts[category] ? "d_icon dropdown" : "d_forward", Color.white);
            DrawIcon(new Rect(rect.x + 28f, rect.y + 5f, 16f, 16f), CATEGORY_ICONS[category], isEnabled ? Color.white : new Color(1f, 1f, 1f, 0.35f));

            GUI.Label(new Rect(rect.x + 50f, rect.y, rect.width - 160f, rect.height), Nicify(category), _groupLabelStyle);

            var badgeText = isEnabled ? count.ToString() : $"{count} · skipped";
            var badgeSize = _tileLabelStyle.CalcSize(new GUIContent(badgeText));
            var badgeRect = new Rect(rect.xMax - badgeSize.x - 22f, rect.y + 5f, badgeSize.x + 14f, 16f);
            EditorGUI.DrawRect(badgeRect, isEnabled ? new Color(color.r, color.g, color.b, 0.25f) : new Color(0.5f, 0.5f, 0.5f, 0.2f));
            GUI.Label(badgeRect, badgeText, _tileLabelStyle);

            if (IsClicked(rect))
                _foldouts[category] = !_foldouts[category];
        }

        private void DrawRow(PlannedChange change, int index, ChangeCategory category)
        {
            var rect = GUILayoutUtility.GetRect(0, ROW_HEIGHT, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Layout)
                return;

            var color = CATEGORY_COLORS[category];
            EditorGUI.DrawRect(rect, index % 2 == 0 ? RowColor : RowAltColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 2f, rect.height), new Color(color.r, color.g, color.b, 0.5f));

            bool isHovered = rect.Contains(Event.current.mousePosition);
            if (isHovered)
                EditorGUI.DrawRect(rect, HoverColor);

            bool isAsset = change.Path.StartsWith("Assets/");
            var iconRect = new Rect(rect.x + 12f, rect.y + 11f, 16f, 16f);
            var cachedIcon = isAsset ? AssetDatabase.GetCachedIcon(change.Path) : null;
            if (cachedIcon != null)
                GUI.DrawTexture(iconRect, cachedIcon, ScaleMode.ScaleToFit);
            else
                DrawIcon(iconRect, CATEGORY_ICONS[category], Color.white);

            var name = isAsset ? Path.GetFileName(change.Path) : change.Path;
            var folder = isAsset ? Path.GetDirectoryName(change.Path)?.Replace('\\', '/') : string.Empty;
            var nameWidth = Mathf.Min(_rowNameStyle.CalcSize(new GUIContent(name)).x, rect.width * 0.5f);

            GUI.Label(new Rect(rect.x + 36f, rect.y + 3f, nameWidth, 17f), name, _rowNameStyle);
            GUI.Label(new Rect(rect.x + 42f + nameWidth, rect.y + 4f, rect.width - nameWidth - 50f, 16f), folder, _rowFolderStyle);
            GUI.Label(new Rect(rect.x + 36f, rect.y + 19f, rect.width - 44f, 16f), new GUIContent(change.Description, change.Description), _rowDescriptionStyle);

            if (isAsset && IsClicked(rect))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(change.Path);
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = asset;
            }
        }

        private void DrawEmptyState(string iconName, string message)
        {
            var rect = GUILayoutUtility.GetRect(0, 110f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, CardColor);
            DrawIcon(new Rect(rect.center.x - 16f, rect.y + 22f, 32f, 32f), iconName, Color.white);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 62f, rect.width - 20f, 40f), message, _emptyStyle);
            GUILayout.FlexibleSpace();
        }

        private void DrawStatusBar()
        {
            var rect = GUILayoutUtility.GetRect(0, 22f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, HeaderColor);

            _statusStyle.normal.textColor = _isStatusSuccess ? MutedTextColor : WarningColor;
            GUI.Label(new Rect(rect.x + 10f, rect.y, rect.width * 0.6f, rect.height), _status, _statusStyle);

            if (_changes != null)
                GUI.Label(new Rect(rect.x, rect.y, rect.width - 10f, rect.height), $"{_dependencyCount} build assets · {_changes.Count} changes", _statusRightStyle);
        }

        private static Texture GetIcon(string iconName)
        {
            if (ICON_CACHE.TryGetValue(iconName, out var cached))
                return cached;

            var icon = EditorGUIUtility.FindTexture(iconName);
            if (icon == null && iconName.StartsWith("d_"))
                icon = EditorGUIUtility.FindTexture(iconName.Substring(2));

            ICON_CACHE[iconName] = icon;
            return icon;
        }

        private static void DrawIcon(Rect rect, string iconName, Color tint)
        {
            var icon = GetIcon(iconName);
            if (icon == null)
                return;

            var previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        #endregion

        #region Private

        private void Analyze()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Build Size Optimizer", "Collecting build dependencies...", 0.5f);
                var startTime = DateTime.Now;
                _changes = BuildSizePlanner.Plan(_config, out _dependencyCount);
                _status = $"Analyzed at {DateTime.Now:HH:mm:ss} in {(DateTime.Now - startTime).TotalSeconds:0.0}s";
                _isStatusSuccess = true;
            }
            catch (Exception exception)
            {
                _changes = null;
                _status = $"Analyze failed: {exception.Message}";
                _isStatusSuccess = false;
                Debug.LogException(exception);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void ApplySelected()
        {
            var selected = _changes.Where(c => _enabledCategories[c.Category]).ToList();
            if (selected.Count == 0)
                return;

            if (!EditorUtility.DisplayDialog("Build Size Optimizer", $"Apply {selected.Count} changes?\n\nImport settings will be modified and assets reimported.", "Apply", "Cancel"))
                return;

            var startTime = DateTime.Now;
            BuildSizePlanner.Apply(selected);
            Analyze();
            _status = $"Applied {selected.Count} changes in {(DateTime.Now - startTime).TotalSeconds:0.0}s";
            _isStatusSuccess = true;
        }

        private bool IsClicked(Rect rect)
        {
            var current = Event.current;
            if (current.type != EventType.MouseDown || current.button != 0 || !rect.Contains(current.mousePosition))
                return false;

            current.Use();
            Repaint();
            return true;
        }

        private bool MatchesFilter(PlannedChange change)
        {
            if (string.IsNullOrEmpty(_filter))
                return true;

            return change.Path.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
                || change.Description.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void SetAllFoldouts(bool isExpanded)
        {
            foreach (var category in _foldouts.Keys.ToList())
                _foldouts[category] = isExpanded;
        }

        private void CreateConfig()
        {
            var path = EditorUtility.SaveFilePanelInProject("Create Build Size Optimizer Config", "BuildSizeOptimizerConfig", "asset", string.Empty);
            if (string.IsNullOrEmpty(path))
                return;

            var config = CreateInstance<BuildSizeOptimizerConfig>();
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();

            _config = config;
            EditorPrefs.SetString(CONFIG_PREF_KEY, path);
            _changes = null;
            Selection.activeObject = config;
        }

        private static string Nicify(ChangeCategory category) => ObjectNames.NicifyVariableName(category.ToString());

        private void InitStyles()
        {
            if (_titleStyle != null)
                return;

            _contentStyle = new GUIStyle { padding = new RectOffset(PADDING, PADDING, PADDING, PADDING) };

            _titleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16 };
            _subtitleStyle = new GUIStyle(EditorStyles.label) { fontSize = 11 };
            _subtitleStyle.normal.textColor = MutedTextColor;

            _tileCountStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            _tileLabelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
            _tileLabelStyle.normal.textColor = MutedTextColor;

            _groupLabelStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleLeft, fontSize = 12 };

            _rowNameStyle = new GUIStyle(EditorStyles.boldLabel) { clipping = TextClipping.Clip };
            _rowFolderStyle = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip };
            _rowFolderStyle.normal.textColor = MutedTextColor;
            _rowDescriptionStyle = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip };

            _statusStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleLeft };
            _statusRightStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight };
            _statusRightStyle.normal.textColor = MutedTextColor;

            _emptyStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { alignment = TextAnchor.UpperCenter };
            _emptyStyle.normal.textColor = MutedTextColor;

            _bigButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
        }

        #endregion
    }
}
