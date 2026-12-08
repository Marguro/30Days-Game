#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gaskellgames.EditorOnly
{
    /// <remarks>
    /// Code created by Gaskellgames: https://gaskellgames.com
    /// </remarks>

    //[CreateAssetMenu(fileName = "GgPackageRef_", menuName = "Gaskellgames/GgCore/GgPackageRef")]
    public class GgPackageRef : GgScriptableObject
    {
        #region Variables

        [SerializeField, ReadOnly]
        [Tooltip("The version reference of this package.")]
        private SemanticVersion version;

        [SerializeField, ReadOnly]
        [Tooltip("The copyright notice of this package.")]
        private CopyrightNotice copyright;

        [SerializeField, ReadOnly]
        [Tooltip("The local file path of this PackageRef.")]
        private string pathRef;
        
        private string PathRef => AssetDatabase.GetAssetPath(this).Replace($"/{this.name}.asset", "");

        #endregion
        
        //----------------------------------------------------------------------------------------------------
        
        #region OnValidate

        private void OnValidate()
        {
            pathRef = PathRef;
        }

        #endregion
        
        //----------------------------------------------------------------------------------------------------
        
        #region Static Methods
        
        private static List<GgPackageRef> GgPackageRefs;
        
        [InitializeOnLoadMethod]
        private static void CacheRefs()
        {
            GgPackageRefs = EditorExtensions.GetAllAssetsByType<GgPackageRef>();
        }
        
        /// <summary>
        /// Get the version from the package reference, if one exists.
        /// </summary>
        /// <param name="packageRefName"></param>
        /// <param name="version"></param>
        /// <returns></returns>
        public static bool TryGetVersion(string packageRefName, out SemanticVersion version)
        {
            GgPackageRefs ??= EditorExtensions.GetAllAssetsByType<GgPackageRef>();
            foreach (GgPackageRef pathRefInstance in GgPackageRefs)
            {
                if (pathRefInstance.name != packageRefName) { continue; }
                version = pathRefInstance.version;
                return true;
            }

            version = new SemanticVersion();
            return false;
        }
        
        /// <summary>
        /// Get the copyright info from the package reference, if one exists.
        /// </summary>
        /// <param name="packageRefName"></param>
        /// <param name="copyright"></param>
        /// <returns></returns>
        public static bool TryGetCopyright(string packageRefName, out CopyrightNotice copyright)
        {
            GgPackageRefs ??= EditorExtensions.GetAllAssetsByType<GgPackageRef>();
            foreach (GgPackageRef pathRefInstance in GgPackageRefs)
            {
                if (pathRefInstance.name != packageRefName) { continue; }
                copyright = pathRefInstance.copyright;
                return true;
            }

            copyright = new CopyrightNotice();
            return false;
        }
        
        /// <summary>
        /// Get the file path of the package reference, if one exists, with the relative path appended.
        /// </summary>
        /// <param name="packageRefName"></param>
        /// <param name="relativePath"></param>
        /// <param name="filePath"></param>
        /// <returns></returns>
        public static bool TryGetFullFilePath(string packageRefName, string relativePath, out string filePath)
        {
            GgPackageRefs ??= EditorExtensions.GetAllAssetsByType<GgPackageRef>();
            foreach (GgPackageRef pathRefInstance in GgPackageRefs)
            {
                if (pathRefInstance.name != packageRefName) { continue; }
                filePath = pathRefInstance.PathRef + relativePath;
                return true;
            }

            filePath = string.Empty;
            return false;
        }
        
        #endregion
        
    } // class end
}
#endif