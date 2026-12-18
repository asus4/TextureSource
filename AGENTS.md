# TextureSource

Unity 6.7 LTS project for the `com.github.asus4.texture-source` package.
TextureSource gives one API for textures from a webcam, a video, an image or AR Foundation.

## Layout

- `Packages/com.github.asus4.texture-source/`: the package. The root `README.md` and `LICENSE` link to it.
- `Assets/Samples/`: `SampleScene`, a source asset for each kind, and test videos.
- `.github/workflows/publish.yaml`: signs the package when you push a `v*` tag.
- `scripts/create-release.sh`: creates a draft GitHub release by hand.

## Code

- The package supports Unity 2020.3 and later.
- Static fields need `[NoAutoStaticsCleanup]` or `[AutoStaticsCleanup]`.
  `Runtime/LifecycleAttributes.cs` lets Unity versions before 6.5 compile them.
- The AR Foundation code compiles only with `com.unity.xr.arfoundation`. This project doesn't have it.
- The AR Foundation files and `Utils.cs` use CRLF line endings. Keep them.

## Webcam

- Open the Editor from Unity Hub, or with
  `open -a "/Applications/Unity/Hub/Editor/<version>/Unity.app" --args -projectPath "$PWD"`.
- When `unity open` or another terminal command starts Unity, macOS blocks the camera and microphone.
  The webcam texture then stays blank.

## Release

1. Bump `version` in `package.json` and in the README install example.
2. Push a `v<version>` tag. The workflow attaches the signed `.tgz` to a draft release.
3. Check the draft, then run `npm publish <tgz> --tag latest`.
