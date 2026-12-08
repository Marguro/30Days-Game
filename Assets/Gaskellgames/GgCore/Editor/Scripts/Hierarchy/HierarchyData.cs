using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gaskellgames
{
    /// <remarks>
    /// Code created by Gaskellgames: https://gaskellgames.com
    /// </remarks>
    
    [Serializable]
    public class HierarchyData
    {
        [Tooltip("The indent level of the gameObject in the hierarchy.")]
        public int indentLevel;
        
        [Tooltip("Whether the gameObject in the hierarchy has any child objects.")]
        public bool hasChild;
        
        [Tooltip("Whether the gameObject is the final child in the hierarchy.")]
        public bool isFinalChild;
        
        [Tooltip("Whether the gameObject's parent is the final child in the hierarchy.")]
        public List<bool> parentIsFinalChild;
        
        [Tooltip("All components this gameObject has.")]
#pragma warning disable UAC1001
        public List<Type> components;
#pragma warning restore UAC1001
        
        [Tooltip("The total number of components this gameObject has.")]
        public int componentCount;

        public HierarchyData(int indentLevel, bool hasChild, List<bool> parentIsFinalChild, bool isFinalChild, List<Type> components)
        {
            this.indentLevel = indentLevel;
            this.hasChild = hasChild;
            this.parentIsFinalChild = parentIsFinalChild;
            this.isFinalChild = isFinalChild;
            this.components = components;
            this.componentCount = components.Count;
        }

    } // class end
}