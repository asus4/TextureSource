# Texture Source

[![upm](https://img.shields.io/npm/v/com.github.asus4.texture-source?label=upm)](https://www.npmjs.com/package/com.github.asus4.texture-source)

TextureSource is a utility that provides a consistent API to get the texture from various sources.

![virtual-texture](https://github.com/asus4/TextureSource/assets/357497/e52f80d2-b1be-4cfa-81f7-76cdafe271bc)

## Example API Usage

```c#
using TextureSource;
using UnityEngine;

[RequireComponent(typeof(VirtualTextureSource))]
public class TextureSourceSample: MonoBehaviour
{
    private void Start()
    {
        // Listen to OnTexture event from VirtualTextureSource
        // Also able to bind in the inspector
        if (TryGetComponent(out VirtualTextureSource source))
        {
            source.OnTexture.AddListener(OnTexture);
        }
    }

    private void OnDestroy()
    {
        if (TryGetComponent(out VirtualTextureSource source))
        {
            source.OnTexture.RemoveListener(OnTexture);
        }
    }

    public void OnTexture(Texture texture)
    {
        // Do whatever 🥳
        // You don't need to think about webcam texture rotation.
    }   
}
```

## Install via UPM

Add the following setting to `Packages/manifest.json`

```json
{
  "scopedRegistries": [
    {
      "name": "npm",
      "url": "https://registry.npmjs.com",
      "scopes": [
        "com.github.asus4"
      ]
    }
  ],
  "dependencies": {
    "com.github.asus4.texture-source": "0.3.7",
    ...// other dependencies
  }
}
```

> [!NOTE]
> By default, Unity 6.7 and later only allow packages from Unity, the Asset Store and your own organizations.
> To install this package, open **Project Settings > Package Manager**, turn on **Advanced**, and select **Valid Signatures**.
> See [package security settings](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/upm-signature-lp/upm-pkg-sec-settings).
>
> ![The Advanced checkbox in the Package Manager settings](https://github.com/user-attachments/assets/5d4c2d9b-d94c-4ec6-9ff8-3e8b8b6e7480)

## How To Use

After installing the library, attach `VirtualTextureSource` to the GameObject.

![virtual-texture](https://github.com/asus4/TextureSource/assets/357497/e52f80d2-b1be-4cfa-81f7-76cdafe271bc)

Then, right-click on the project panel and create the TextureSource scriptable object that you want to use. You can set different sources for the Editor and Runtime.

![scriptable-object](https://github.com/asus4/TextureSource/assets/357497/6c4862e2-5298-4f4e-8cd5-076d54d46db8)

Currently provides the following sources:

### WebCam Texture Source

Includes correcting device rotation.

![webcam-texture-source](https://github.com/asus4/TextureSource/assets/357497/407f7372-b214-4ba9-9093-2b39755b905b)

### Video Texture Source

Useful when using test videos only in the Editor.

![video-texture-source](https://github.com/asus4/TextureSource/assets/357497/8e38ed1a-d2d8-4e16-9fc4-e5d4c6d0a888)

### Image Texture Source

Test with static images.

`OnTexture` event is invoked every frame if the `sendContinuousUpdate` is enabled.

![image-texture-source](https://github.com/asus4/TextureSource/assets/357497/3d7eef4b-40c5-40b4-8403-b70f394ce938)

### AR Foundation Texture Source

Provides AR camera texture access. It supports both ARCore/ARKit.

![ar-foundation-texture-source](https://github.com/asus4/TextureSource/assets/357497/5ac82a8a-0554-41a2-b9ef-c03ebd60c6ff)

### Multi Texture Source

Switches between several sources. Call `Next()` or `Select(index)`, or show an image file with `ShowImage()`.

With the [Unity Pipeline](https://docs.unity3d.com/Packages/com.unity.pipeline@latest) package (`com.unity.pipeline`), AI agents can control it from the command line:

```bash
unity command texture_source list                    # sources, the active one, and the texture size
unity command texture_source select --index 1        # play another source
unity command texture_source next
unity command texture_source get_settings            # settings of the active source as JSON
unity command texture_source set_settings --settings '{"resolution":{"x":640,"y":480}}'
unity command texture_source show_image --path test.png
unity command texture_source clear_image
unity command texture_source capture --output-path frame.png
```

## Acknowledgement

Inspired from [TestTools](https://github.com/keijiro/TestTools)

## License

[MIT](https://github.com/asus4/TextureSource/blob/main/Packages/com.github.asus4.texture-source/LICENSE)
