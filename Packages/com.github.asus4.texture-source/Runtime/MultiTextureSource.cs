namespace TextureSource
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Plays one of several sources. Switch between them with Next or Select, or show an image file instead.
    /// With the com.unity.pipeline package, the `texture_source` commands control it from the command line.
    /// </summary>
    [CreateAssetMenu(menuName = "ScriptableObject/Texture Source/Multi", fileName = "MultiTextureSource")]
    public sealed class MultiTextureSource : BaseTextureSource
    {
        [SerializeField]
        [Tooltip("Sources to switch between")]
        private BaseTextureSource[] sources = default;

        [SerializeField]
        [Tooltip("Index of the source to play")]
        private int activeIndex = 0;

        private BaseTextureSource runningSource;
        private Texture2D image;
        private bool imageUpdated;
        private bool isRunning;

        public IReadOnlyList<BaseTextureSource> Sources => sources ?? System.Array.Empty<BaseTextureSource>();
        public int ActiveIndex => activeIndex;
        public BaseTextureSource ActiveSource => IsValidIndex(activeIndex) ? sources[activeIndex] : null;
        public bool IsRunning => isRunning;

        /// <summary>
        /// The image that replaces the sources, or null
        /// </summary>
        public Texture2D Image => image;

        public override bool DidUpdateThisFrame
        {
            get
            {
                if (image != null)
                {
                    bool updated = imageUpdated;
                    imageUpdated = false;
                    return updated;
                }
                return runningSource != null && runningSource.DidUpdateThisFrame;
            }
        }

        public override Texture Texture => image != null
            ? image
            : runningSource != null ? runningSource.Texture : null;

        public override Matrix4x4 TransformMatrix => image == null && runningSource != null
            ? runningSource.TransformMatrix
            : Matrix4x4.identity;

        public override Vector2Int TransformSize => image == null && runningSource != null
            ? runningSource.TransformSize
            : base.TransformSize;

        public override void Start()
        {
            if (isRunning)
            {
                return;
            }
            isRunning = true;
            if (image != null)
            {
                // Send the image again, for example after Stop() and Start()
                imageUpdated = true;
            }
            else
            {
                StartActiveSource();
            }
        }

        public override void Stop()
        {
            isRunning = false;
            StopRunningSource();
        }

        public override void Next()
        {
            // Skip empty slots, such as a deleted source asset
            int count = Sources.Count;
            for (int i = 1; i <= count; i++)
            {
                int index = (activeIndex + i) % count;
                if (IsValidIndex(index))
                {
                    Select(index);
                    return;
                }
            }
        }

        /// <summary>
        /// Play the source at the index. It also hides the image.
        /// </summary>
        public void Select(int index)
        {
            if (!IsValidIndex(index))
            {
                throw new System.ArgumentOutOfRangeException(nameof(index), $"Index {index} is out of range: there are {Sources.Count} sources.");
            }
            ClearImageTexture();
            StopRunningSource();
            activeIndex = index;
            if (isRunning)
            {
                StartActiveSource();
            }
        }

        /// <summary>
        /// Restart the active source, for example to apply changed settings
        /// </summary>
        public void Restart()
        {
            StopRunningSource();
            if (isRunning && image == null)
            {
                StartActiveSource();
            }
        }

        /// <summary>
        /// Show an image instead of the sources
        /// </summary>
        /// <param name="data">PNG or JPG data</param>
        /// <returns>False if the data isn't a PNG or JPG image</returns>
        public bool ShowImage(byte[] data)
        {
            var texture = new Texture2D(2, 2) { hideFlags = HideFlags.DontSave };
            if (!texture.LoadImage(data))
            {
                DestroyTexture(texture);
                return false;
            }
            ClearImageTexture();
            StopRunningSource();
            image = texture;
            imageUpdated = true;
            return true;
        }

        /// <summary>
        /// Hide the image and play the active source again
        /// </summary>
        public void ClearImage()
        {
            ClearImageTexture();
            if (isRunning && runningSource == null)
            {
                StartActiveSource();
            }
        }

        private void OnDisable()
        {
            // The asset is unloading: free the image
            ClearImageTexture();
        }

        private bool IsValidIndex(int index) => index >= 0 && index < Sources.Count && sources[index] != null;

        private void StartActiveSource()
        {
            var source = ActiveSource;
            if (source == null)
            {
                Debug.LogError($"{name}: no source at index {activeIndex}.", this);
                return;
            }
            if (PlaysItself())
            {
                Debug.LogError($"{name}: the active sources form a loop, for example A plays B and B plays A.", this);
                return;
            }
            source.Start();
            runningSource = source;
        }

        // Follow the active source through nested MultiTextureSources and look for a loop
        private bool PlaysItself()
        {
            var visited = new HashSet<MultiTextureSource> { this };
            var source = ActiveSource;
            while (source is MultiTextureSource multi)
            {
                if (!visited.Add(multi))
                {
                    return true;
                }
                source = multi.ActiveSource;
            }
            return false;
        }

        private void StopRunningSource()
        {
            if (runningSource != null)
            {
                runningSource.Stop();
                runningSource = null;
            }
        }

        private void ClearImageTexture()
        {
            if (image != null)
            {
                DestroyTexture(image);
                image = null;
            }
            imageUpdated = false;
        }

        private static void DestroyTexture(Object obj)
        {
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
