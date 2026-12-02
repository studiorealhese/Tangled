using UnityEditor;

namespace Tangled.EditorTools
{
    /// <summary>
    /// The kit's OBJ files in Assets/Tangled/Models are read directly by ForestSceneBuilder (via ObjModelBaker).
    /// If someone drags one into a scene by hand, this keeps it usable under URP: no Built-in Standard
    /// materials (which render pink in URP), and calculated faceted normals (the OBJs have none).
    /// </summary>
    public class KitModelImportSettings : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Tangled/Models/") || !assetPath.EndsWith(".obj")) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 0f;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
        }
    }
}
