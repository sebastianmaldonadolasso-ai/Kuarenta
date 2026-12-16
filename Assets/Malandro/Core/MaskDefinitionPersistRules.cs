namespace Malandro.Core
{
    /// <summary>
    /// Reglas puras: cuándo es seguro persistir sub-assets de MaskDefinition
    /// (AddObjectToAsset). Unity lo prohíbe en import workers / refresh.
    /// </summary>
    public static class MaskDefinitionPersistRules
    {
        public static bool MayPersistSubAsset(
            bool isAssetImportWorkerProcess,
            bool editorIsUpdating,
            bool editorIsCompiling)
        {
            if (isAssetImportWorkerProcess) return false;
            if (editorIsUpdating) return false;
            if (editorIsCompiling) return false;
            return true;
        }
    }
}
