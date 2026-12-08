using System;
using UnityEngine;

namespace Gaskellgames
{
    /// <summary>
    /// Code created by Gaskellgames: https://gaskellgames.com
    /// </summary>

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class UnitAttribute : PropertyAttribute
    {
        public Units unit;
        
        public string customLabel;
        
        public string customTooltip;
        
        public UnitAttribute(Units unit)
        {
            this.unit = unit;
        }
        
        public UnitAttribute(Units unit, string customLabel)
        {
            this.unit = unit;
            this.customLabel = customLabel;
        }
        
        public UnitAttribute(Units unit, string customLabel, string customTooltip)
        {
            this.unit = unit;
            this.customLabel = customLabel;
            this.customTooltip = customTooltip;
        }
        
    } // class end
}