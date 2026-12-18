// The commands need the com.unity.pipeline package
#if TEXTURE_SOURCE_PIPELINE
namespace TextureSource.Editor
{
    using System.IO;
    using System.Linq;
    using Newtonsoft.Json.Linq;
    using Unity.Pipeline.Commands;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Command-line control of a <see cref="MultiTextureSource"/>, for example by AI agents.
    /// Run them with `unity command texture_source &lt;name&gt;`.
    /// </summary>
    internal static class TextureSourceCliCommands
    {
        private const string Group = "texture_source";
        private const string AssetArg = "Path of the MultiTextureSource asset. Needed only when the project has more than one.";

        [CliGroupCommand(Group, "List the MultiTextureSource assets, their sources and what they play.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode List(CommandContext cmd)
        {
            var multiSources = FindMultiSources();
            if (multiSources.Length == 0)
            {
                cmd.Log.Error("No MultiTextureSource asset found. Create one with Assets > Create > ScriptableObject > Texture Source > Multi.");
                return ExitCode.NotFound;
            }
            foreach (var multiSource in multiSources)
            {
                cmd.Result.WriteRecord(Describe(multiSource));
            }
            return ExitCode.Success;
        }

        [CliGroupCommand(Group, "Play the source at an index, or with a name. Also hides the image. Outside Play mode the choice is saved in the asset, and you can undo it.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode Select(
            CommandContext cmd,
            [CliArg("index", "Index of the source, as 'list' shows it.")] int index = -1,
            [CliArg("name", "Name of the source asset. Used when index isn't set.")] string sourceName = null,
            [CliArg("asset", AssetArg)] string asset = null)
        {
            if (!TryGetMultiSource(cmd, asset, out var multiSource, out var failure))
            {
                return failure;
            }
            if (index < 0 && string.IsNullOrEmpty(sourceName))
            {
                cmd.Log.Error("Set 'index' or 'name'. Run 'list' to see the sources.");
                return ExitCode.InvalidUsage;
            }
            if (index < 0)
            {
                index = multiSource.Sources.ToList().FindIndex(s => s != null && s.name == sourceName);
            }
            if (index < 0 || index >= multiSource.Sources.Count || multiSource.Sources[index] == null)
            {
                string target = string.IsNullOrEmpty(sourceName) ? $"index {index}" : $"name '{sourceName}'";
                cmd.Log.Error($"No source with {target}. Run 'list' to see the sources.");
                return ExitCode.InvalidUsage;
            }
            using (new SaveOutsidePlayMode(multiSource, "Select Texture Source"))
            {
                multiSource.Select(index);
            }
            cmd.Result.Write(Describe(multiSource));
            return ExitCode.Success;
        }

        [CliGroupCommand(Group, "Play the next source. Outside Play mode the choice is saved in the asset, and you can undo it.", Effect = CommandEffect.Additive)]
        internal static ExitCode Next(
            CommandContext cmd,
            [CliArg("asset", AssetArg)] string asset = null)
        {
            if (!TryGetMultiSource(cmd, asset, out var multiSource, out var failure))
            {
                return failure;
            }
            using (new SaveOutsidePlayMode(multiSource, "Next Texture Source"))
            {
                multiSource.Next();
            }
            cmd.Result.Write(Describe(multiSource));
            return ExitCode.Success;
        }

        [CliGroupCommand(Group, "Get the settings of the active source as JSON.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode GetSettings(
            CommandContext cmd,
            [CliArg("asset", AssetArg)] string asset = null)
        {
            if (!TryGetActiveSource(cmd, asset, out _, out var source, out var failure))
            {
                return failure;
            }
            cmd.Result.Write(DescribeSettings(source));
            return ExitCode.Success;
        }

        [CliGroupCommand(Group, "Change settings of the active source and restart it. Fields you leave out keep their values. Outside Play mode the change is saved in the source asset, and you can undo it.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode SetSettings(
            CommandContext cmd,
            [CliArg("settings", "JSON object with the fields to change, as 'get_settings' shows them. For example: {\"resolution\":{\"x\":1280,\"y\":720}}", Required = true)] string settings,
            [CliArg("asset", AssetArg)] string asset = null)
        {
            if (!TryGetActiveSource(cmd, asset, out var multiSource, out var source, out var failure))
            {
                return failure;
            }
            JObject changes;
            try
            {
                changes = JObject.Parse(settings);
            }
            catch (Newtonsoft.Json.JsonReaderException e)
            {
                cmd.Log.Error($"'settings' isn't a JSON object: {e.Message}");
                return ExitCode.InvalidUsage;
            }
            var current = ReadSettings(source, out string rootKey);
            var unknown = changes.Properties().Select(p => p.Name).Where(name => current[name] == null).ToArray();
            if (unknown.Length > 0)
            {
                cmd.Log.Error($"Unknown settings: {string.Join(", ", unknown)}. Use one of: {string.Join(", ", current.Properties().Select(p => p.Name))}");
                return ExitCode.InvalidUsage;
            }

            using (new SaveOutsidePlayMode(source, "Set Texture Source Settings"))
            {
                // EditorJsonUtility expects the fields under the same root key that ToJson writes
                EditorJsonUtility.FromJsonOverwrite(new JObject { [rootKey] = changes }.ToString(), source);
            }
            multiSource.Restart();
            cmd.Result.Write(DescribeSettings(source));
            return ExitCode.Success;
        }

        [CliGroupCommand(Group, "Show a PNG or JPG file instead of the sources, until 'clear_image' or 'select'.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode ShowImage(
            CommandContext cmd,
            [CliArg("path", "Image file: absolute, or relative to the project folder.", Required = true)] string path,
            [CliArg("asset", AssetArg)] string asset = null)
        {
            if (!TryGetMultiSource(cmd, asset, out var multiSource, out var failure))
            {
                return failure;
            }
            string fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
            {
                cmd.Log.Error($"No file at '{fullPath}'.");
                return ExitCode.NotFound;
            }
            if (!multiSource.ShowImage(File.ReadAllBytes(fullPath)))
            {
                cmd.Log.Error($"'{fullPath}' isn't a PNG or JPG image.");
                return ExitCode.InvalidUsage;
            }
            cmd.Result.Write(Describe(multiSource));
            return ExitCode.Success;
        }

        [CliGroupCommand(Group, "Hide the image and play the active source again.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode ClearImage(
            CommandContext cmd,
            [CliArg("asset", AssetArg)] string asset = null)
        {
            if (!TryGetMultiSource(cmd, asset, out var multiSource, out var failure))
            {
                return failure;
            }
            multiSource.ClearImage();
            cmd.Result.Write(Describe(multiSource));
            return ExitCode.Success;
        }

        [CliGroupCommand(Group, "Save the current texture as a PNG, before any transform. Works while the source plays, usually in Play mode.", Effect = CommandEffect.Destructive)]
        internal static ExitCode Capture(
            CommandContext cmd,
            [CliArg("output-path", "PNG file to write: absolute, or relative to the project folder. Overwrites an existing file.", Required = true)] string outputPath,
            [CliArg("asset", AssetArg)] string asset = null)
        {
            if (!TryGetMultiSource(cmd, asset, out var multiSource, out var failure))
            {
                return failure;
            }
            var texture = multiSource.Texture;
            if (texture == null || texture.width < 20)
            {
                cmd.Log.Error("No texture yet. Enter Play mode, and wait a moment for the source to start.");
                return ExitCode.NotFound;
            }

            var temp = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var readable = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(texture, temp);
                RenderTexture.active = temp;
                readable.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                readable.Apply();
                string fullPath = Path.GetFullPath(outputPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                File.WriteAllBytes(fullPath, readable.EncodeToPNG());
                cmd.Result.Write(new { path = fullPath, width = texture.width, height = texture.height });
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temp);
                Object.DestroyImmediate(readable);
            }
            return ExitCode.Success;
        }

        private static MultiTextureSource[] FindMultiSources()
        {
            return AssetDatabase.FindAssets($"t:{nameof(MultiTextureSource)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<MultiTextureSource>)
                .Where(multiSource => multiSource != null)
                .ToArray();
        }

        private static bool TryGetMultiSource(CommandContext cmd, string asset, out MultiTextureSource multiSource, out ExitCode failure)
        {
            failure = ExitCode.Success;
            if (!string.IsNullOrEmpty(asset))
            {
                multiSource = AssetDatabase.LoadAssetAtPath<MultiTextureSource>(asset);
                if (multiSource == null)
                {
                    cmd.Log.Error($"No MultiTextureSource at '{asset}'.");
                    failure = ExitCode.NotFound;
                }
                return multiSource != null;
            }

            var multiSources = FindMultiSources();
            // Prefer the one that plays now
            var running = multiSources.Where(a => a.IsRunning).ToArray();
            var candidates = running.Length > 0 ? running : multiSources;
            if (candidates.Length == 1)
            {
                multiSource = candidates[0];
                return true;
            }

            multiSource = null;
            if (candidates.Length == 0)
            {
                cmd.Log.Error("No MultiTextureSource asset found. Create one with Assets > Create > ScriptableObject > Texture Source > Multi.");
                failure = ExitCode.NotFound;
            }
            else
            {
                cmd.Log.Error($"Found {candidates.Length} MultiTextureSource assets. Choose one with 'asset': {string.Join(", ", candidates.Select(AssetDatabase.GetAssetPath))}");
                failure = ExitCode.InvalidUsage;
            }
            return false;
        }

        private static bool TryGetActiveSource(CommandContext cmd, string asset, out MultiTextureSource multiSource, out BaseTextureSource source, out ExitCode failure)
        {
            source = null;
            if (!TryGetMultiSource(cmd, asset, out multiSource, out failure))
            {
                return false;
            }
            source = multiSource.ActiveSource;
            if (source == null)
            {
                cmd.Log.Error($"'{multiSource.name}' has no source at index {multiSource.ActiveIndex}.");
                failure = ExitCode.NotFound;
                return false;
            }
            return true;
        }

        // Outside Play mode, record an undo step and save the change in the asset.
        // In Play mode, keep the change in memory only, so the asset file doesn't change.
        private readonly struct SaveOutsidePlayMode : System.IDisposable
        {
            private readonly Object target;

            public SaveOutsidePlayMode(Object target, string undoName)
            {
                this.target = EditorApplication.isPlayingOrWillChangePlaymode ? null : target;
                if (this.target != null)
                {
                    Undo.RecordObject(this.target, undoName);
                }
            }

            public void Dispose()
            {
                if (target != null)
                {
                    EditorUtility.SetDirty(target);
                }
            }
        }

        // The serialized fields of a source, without Unity's own m_ fields
        private static JObject ReadSettings(Object source, out string rootKey)
        {
            var root = JObject.Parse(EditorJsonUtility.ToJson(source));
            var first = root.Properties().First();
            rootKey = first.Name;
            var fields = (JObject)first.Value;
            foreach (var property in fields.Properties().Where(p => p.Name.StartsWith("m_")).ToArray())
            {
                property.Remove();
            }
            return fields;
        }

        private static object DescribeSettings(BaseTextureSource source)
        {
            return new
            {
                source = source.name,
                type = source.GetType().Name,
                settings = ReadSettings(source, out _),
            };
        }

        private static object Describe(MultiTextureSource multiSource)
        {
            var texture = multiSource.Texture;
            return new
            {
                asset = AssetDatabase.GetAssetPath(multiSource),
                running = multiSource.IsRunning,
                activeIndex = multiSource.ActiveIndex,
                activeSource = multiSource.ActiveSource != null ? multiSource.ActiveSource.name : null,
                showingImage = multiSource.Image != null,
                texture = texture != null ? $"{texture.width}x{texture.height}" : null,
                sources = multiSource.Sources
                    .Select((s, i) => new { index = i, name = s != null ? s.name : null, type = s != null ? s.GetType().Name : null })
                    .ToArray(),
            };
        }
    }
}
#endif // TEXTURE_SOURCE_PIPELINE
