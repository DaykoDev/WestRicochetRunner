using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WestRicochet.EditorTools
{
    public sealed class RevolverIconBaker : EditorWindow
    {
        [SerializeField] private GameObject _model;
        [SerializeField] private string _outputFolder = "Assets/_project/Art/Icons/Revolvers";
        [SerializeField] private string _fileName = "RevolverIcon";

        [SerializeField] private int _resolution = 512;
        [SerializeField] private Vector3 _modelEulerAngles = new(0f, -20f, 0f);
        [SerializeField, Min(1f)] private float _padding = 1.2f;
        [SerializeField] private float _keyLightIntensity = 1.2f;
        [SerializeField] private float _fillLightIntensity = 0.6f;
        [SerializeField] private Color _ambientColor = new(0.55f, 0.55f, 0.55f, 1f);

        [SerializeField] private bool _configureSpriteImport = true;

        [MenuItem("Tools/WestRicochet/Revolver Icon Baker")]
        private static void Open()
        {
            GetWindow<RevolverIconBaker>("Revolver Icon Baker");
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Renders the selected model with a transparent " +
                "background and saves it as a PNG icon.",
                MessageType.Info);

            _model = (GameObject)EditorGUILayout.ObjectField(
                "Model",
                _model,
                typeof(GameObject),
                true);

            _outputFolder = EditorGUILayout.TextField(
                "Output Folder",
                _outputFolder);

            _fileName = EditorGUILayout.TextField(
                "File Name",
                _fileName);

            _resolution = EditorGUILayout.IntPopup(
                "Resolution",
                _resolution,
                new[] { "256", "512", "1024" },
                new[] { 256, 512, 1024 });

            _modelEulerAngles = EditorGUILayout.Vector3Field(
                "Model Rotation",
                _modelEulerAngles);

            _padding = EditorGUILayout.FloatField(
                "Padding",
                _padding);

            _keyLightIntensity = EditorGUILayout.FloatField(
                "Key Light",
                _keyLightIntensity);

            _fillLightIntensity = EditorGUILayout.FloatField(
                "Fill Light",
                _fillLightIntensity);

            _ambientColor = EditorGUILayout.ColorField(
                "Ambient Light",
                _ambientColor);

            _configureSpriteImport = EditorGUILayout.Toggle(
                "Configure Sprite Import",
                _configureSpriteImport);

            using (new EditorGUI.DisabledScope(_model == null))
            {
                if (GUILayout.Button("Bake Icon"))
                {
                    Bake();
                }
            }
        }

        private void Bake()
        {
            if (_model == null)
            {
                return;
            }

            if (_outputFolder.StartsWith("Assets") == false)
            {
                ShowError(
                    "Output folder must be inside the Assets folder.");

                return;
            }

            string fileName = SanitizeFileName(_fileName);

            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = _model.name;
            }

            Directory.CreateDirectory(_outputFolder);

            string path = Path.Combine(
                    _outputFolder,
                    fileName + ".png")
                .Replace('\\', '/');

            if (File.Exists(path) &&
                EditorUtility.DisplayDialog(
                    "Overwrite icon?",
                    $"Icon already exists:\n{path}",
                    "Overwrite",
                    "Cancel") == false)
            {
                return;
            }

            RenderIcon(path);
        }

        private void RenderIcon(string path)
        {
            PreviewRenderUtility preview = null;
            GameObject instance = null;
            RenderTexture renderTexture = null;
            Texture2D texture = null;

            RenderTexture previousActive =
                RenderTexture.active;

            try
            {
                preview = new PreviewRenderUtility();

                instance = Instantiate(_model);
                instance.hideFlags = HideFlags.HideAndDontSave;

                instance.transform.position = Vector3.zero;
                instance.transform.rotation =
                    Quaternion.Euler(_modelEulerAngles);

                preview.AddSingleGO(instance);

                if (TryGetBounds(
                        instance,
                        out Bounds bounds) == false)
                {
                    ShowError(
                        "The model has no Renderer components.");

                    return;
                }

                instance.transform.position -= bounds.center;

                ConfigureCamera(
                    preview.camera,
                    bounds);

                ConfigureLights(preview);

                renderTexture = RenderTexture.GetTemporary(
                    _resolution,
                    _resolution,
                    24,
                    RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB);

                preview.camera.targetTexture = renderTexture;
                preview.camera.Render();

                RenderTexture.active = renderTexture;

                texture = new Texture2D(
                    _resolution,
                    _resolution,
                    TextureFormat.RGBA32,
                    false,
                    false);

                texture.ReadPixels(
                    new Rect(
                        0,
                        0,
                        _resolution,
                        _resolution),
                    0,
                    0);

                texture.Apply();

                File.WriteAllBytes(
                    path,
                    texture.EncodeToPNG());

                AssetDatabase.Refresh();

                if (_configureSpriteImport)
                {
                    ConfigureSprite(path);
                }

                Debug.Log(
                    $"Revolver icon saved: {path}");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                RenderTexture.active = previousActive;

                if (preview != null)
                {
                    preview.camera.targetTexture = null;
                }

                if (texture != null)
                {
                    DestroyImmediate(texture);
                }

                if (renderTexture != null)
                {
                    RenderTexture.ReleaseTemporary(renderTexture);
                }

                if (instance != null)
                {
                    DestroyImmediate(instance);
                }

                preview?.Cleanup();
            }
        }

        private void ConfigureCamera(
            Camera targetCamera,
            Bounds bounds)
        {
            float horizontalSize = Mathf.Max(
                bounds.size.x,
                bounds.size.y);

            float maxDimension = Mathf.Max(
                horizontalSize,
                bounds.size.z);

            float distance = Mathf.Max(
                1f,
                maxDimension * 3f);

            targetCamera.clearFlags =
                CameraClearFlags.SolidColor;

            targetCamera.backgroundColor =
                new Color(0f, 0f, 0f, 0f);

            targetCamera.orthographic = true;

            targetCamera.orthographicSize =
                horizontalSize *
                0.5f *
                Mathf.Max(1f, _padding);

            targetCamera.transform.position =
                new Vector3(0f, 0f, -distance);

            targetCamera.transform.rotation =
                Quaternion.LookRotation(
                    Vector3.zero -
                    targetCamera.transform.position);

            targetCamera.nearClipPlane = 0.01f;
            targetCamera.farClipPlane = distance * 4f;

            targetCamera.allowHDR = false;
            targetCamera.allowMSAA = true;
        }

        private void ConfigureLights(PreviewRenderUtility preview)
        {
            preview.ambientColor = _ambientColor;

            if (preview.lights.Length > 0)
            {
                Light keyLight = preview.lights[0];

                keyLight.enabled = true;
                keyLight.color = Color.white;
                keyLight.intensity = _keyLightIntensity;
                keyLight.shadows = LightShadows.None;
                keyLight.cullingMask = ~0;

                keyLight.transform.rotation =
                    Quaternion.Euler(35f, -35f, 0f);
            }

            if (preview.lights.Length > 1)
            {
                Light fillLight = preview.lights[1];

                fillLight.enabled = true;
                fillLight.color = Color.white;
                fillLight.intensity = _fillLightIntensity;
                fillLight.shadows = LightShadows.None;
                fillLight.cullingMask = ~0;

                fillLight.transform.rotation =
                    Quaternion.Euler(-20f, 145f, 0f);
            }
        }

        private static bool TryGetBounds(
            GameObject instance,
            out Bounds bounds)
        {
            Renderer[] renderers =
                instance.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;

            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return true;
        }

        private static void ConfigureSprite(string path)
        {
            if (AssetImporter.GetAtPath(path)
                is not TextureImporter importer)
            {
                return;
            }

            importer.textureType =
                TextureImporterType.Sprite;

            importer.spriteImportMode =
                SpriteImportMode.Single;

            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;

            importer.SaveAndReimport();
        }

        private static string SanitizeFileName(
            string fileName)
        {
            if (fileName == null)
            {
                return string.Empty;
            }

            string result = fileName.Trim();

            foreach (char invalidCharacter in
                     Path.GetInvalidFileNameChars())
            {
                result = result.Replace(
                    invalidCharacter,
                    '_');
            }

            return result;
        }

        private static void ShowError(string message)
        {
            EditorUtility.DisplayDialog(
                "Revolver Icon Baker",
                message,
                "OK");
        }
    }
}