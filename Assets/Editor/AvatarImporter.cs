using UnityEditor;
using UnityEngine;

/// <summary>Ajustes de importación del avatar 3D (generado con tools/avatar_3d.py).</summary>
class AvatarImporter : AssetPostprocessor
{
    bool IsAvatar => assetPath.StartsWith("Assets/Resources/Avatar3D/") && assetPath.EndsWith(".fbx");

    void OnPreprocessModel()
    {
        if (!IsAvatar) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Legacy; // un solo clip en bucle: no hace falta Animator
        m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; // los nombres deciden el color
        m.importCameras = false;
        m.importLights = false;
        m.isReadable = false;
    }

    void OnPreprocessAnimation()
    {
        if (!IsAvatar) return;
        var m = (ModelImporter)assetImporter;
        var clips = m.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = "Idle";
            c.wrapMode = WrapMode.Loop;
        }
        m.clipAnimations = clips;
    }
}
