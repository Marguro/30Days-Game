using System;
using UnityEngine;

namespace Gaskellgames
{
    /// <remarks>
    /// Code created by Gaskellgames: https://gaskellgames.com
    /// </remarks>

    [Serializable]
    public class FrameCounter
    {
        [SerializeField, ReadOnly]
        [Tooltip("The total frame count of this frame counter.")]
        private int frameCount;
        
        [SerializeField, ReadOnly]
        [Tooltip("The total delta time of this frame counter.")]
        private float deltaTime;
        
        [SerializeField, ReadOnly]
        [Tooltip("The frames per second.")]
        private float fps;
        
        [SerializeField, ReadOnly]
        [Tooltip("How many times per second the frame counter should update.")]
        private float updateRate;
        
        /// <summary>
        /// The frames per second (fps).
        /// </summary>
        public float FramesPerSecond => fps;
        
        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="updateRate"></param>
        public FrameCounter(float updateRate)
        {
            frameCount = 0;
            deltaTime = 0;
            fps = 0;
            this.updateRate = updateRate;
        }
        
        /// <summary>
        /// Handles updating the frame counter. Must be called in 
        /// </summary>
        public void Update(bool fixedUpdate = false)
        {
            frameCount++;
            
            deltaTime += fixedUpdate ? Time.fixedDeltaTime : Time.deltaTime;
            if (deltaTime <= (1.0f / updateRate)) { return; }
            
            fps = frameCount / deltaTime;
            frameCount = 0;
            deltaTime -= 1.0f / updateRate;
        }
        
    } // class end
}