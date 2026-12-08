namespace Gaskellgames
{
    #region Alignment
    
    public enum Alignment
    {
        Left,
        Center,
        Right
    }
    
    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region ButtonAvailability
    
    public enum ButtonAvailability
    {
        Always,
        Playmode,
        EditMode
    }
    
    #endregion
    
    //----------------------------------------------------------------------------------------------------

    #region EasingFunction

    public enum EasingFunction
    {
        Linear,
        
        InQuadratic,
        OutQuadratic,
        InOutQuadratic,
        
        InCubic,
        OutCubic,
        InOutCubic,
        
        InQuartic,
        OutQuartic,
        InOutQuartic,
        
        InQuintic,
        OutQuintic,
        InOutQuintic,
        
        InSine,
        OutSine,
        InOutSine,
        
        InExponential,
        OutExponential,
        InOutExponential,
        
        InCircular,
        OutCircular,
        InOutCircular,
        
        InElastic,
        OutElastic,
        InOutElastic,
        
        InBack,
        OutBack,
        InOutBack,
        
        InBounce,
        OutBounce,
        InOutBounce,
    }

    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region GgLogType

    public enum GgLogType
    {
        /// <summary>
        /// LogType used for extra debug messages.
        /// </summary>
        Debug,
        
        /// <summary>
        /// LogType used for regular log messages.
        /// </summary>
        Info,
        
        /// <summary>
        /// LogType used for Warnings.
        /// </summary>
        Warning,
        
        /// <summary>
        /// LogType used for Errors.
        /// </summary>
        Error,
        
        /// <summary>
        /// LogType used for Asserts. (These could also indicate an error inside Unity itself.)
        /// </summary>
        Assert,
        
        /// <summary>
        /// LogType used for Exceptions.
        /// </summary>
        Exception
    }

    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region GUIColorTarget

    public enum GUIColorTarget
    {
        All,
        Content,
        Background
    }

    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region InfoMessageType

    public enum InfoMessageType
    {
        None,
        Info,
        Warning,
        Error
    }

    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region LogicGate
    
    public enum LogicGate
    {
        /// <summary>
        /// BUFFER: The Output is TRUE if the (single) input is true. Otherwise, the output is FALSE.
        /// </summary>
        BUFFER,
            
        /// <summary>
        /// NOT: The Output is TRUE if the (single) input is false. Otherwise, the output is FALSE.
        /// </summary>
        NOT,
            
        /// <summary>
        /// AND: The output is TRUE when all inputs are true. Otherwise, the output is FALSE.
        /// </summary>
        AND,
            
        /// <summary>
        /// AND: The output is TRUE when any inputs are false. Otherwise, the output is FALSE.
        /// </summary>
        NAND,
            
        /// <summary>
        /// OR: The output is TRUE if any of the inputs are true. Otherwise, FALSE.
        /// </summary>
        OR,
            
        /// <summary>
        /// NOR: The output is TRUE if none of the inputs are true. Otherwise, FALSE.
        /// </summary>
        NOR,
            
        /// <summary>
        /// XOR: The output is TRUE if only one of the inputs are true. Otherwise, FALSE.
        /// </summary>
        XOR,
            
        /// <summary>
        /// XNOR: The output is TRUE if none, or more than one, of the inputs are true. Otherwise, FALSE.
        /// </summary>
        XNOR
    }

    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region RichTextTags
    
    public enum RichTextTags
    {
        Align,
        AllCaps,
        Alpha,
        Bold,
        LineBreak,
        Color,
        CSpace,
        Font,
        FontWeight,
        Gradient,
        Italic,
        Indent,
        LineHeight,
        LineIndent,
        Link,
        Lowercase,
        Margin,
        Mark,
        MSpace,
        NoLineBreak,
        NoParse,
        Page,
        Pos,
        Rotate,
        Strike,
        Size,
        SmallCaps,
        Space,
        Sprite,
        Strikethrough,
        Style,
        Subscript,
        Superscript,
        Underline,
        Uppercase,
        VOffset,
        Width
    }
    
    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region TaskResultType

    public enum TaskResultType
    {
        Failed,
        Timeout,
        Cancelled,
        Complete,
    }

    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region TrackedTaskStatus

    internal enum TrackedTaskStatus
    {
        InProgress,
        Failed,
        Timeout,
        Cancelled,
        Complete,
    }

    #endregion
    
    //----------------------------------------------------------------------------------------------------
    
    #region Units

    public enum Units
    {
        /// <summary> </summary>
        None = 0,
        
        // --- time ---

        /// <summary>
        /// Milliseconds: ms
        /// </summary>
        Milliseconds = 1,

        /// <summary>
        /// Seconds: s
        /// </summary>
        Seconds = 2,

        /// <summary>
        /// Minutes: m
        /// </summary>
        Minutes = 3,

        /// <summary>
        /// Hours: h
        /// </summary>
        Hours = 4,

        /// <summary>
        /// Days: d
        /// </summary>
        Days = 5,
        
        // --- distance ---
        
        /// <summary>
        /// Millimeters: mm
        /// </summary>
        Millimeters = 6,
        
        /// <summary>
        /// Centimeters: cm
        /// </summary>
        Centimeters = 7,
        
        /// <summary>
        /// Meters: m
        /// </summary>
        Meters = 8,
        
        // --- storage ---

        /// <summary>
        /// Bytes: B
        /// </summary>
        Bytes = 9,

        /// <summary>
        /// Kilobytes: kB
        /// </summary>
        Kilobytes = 10,

        /// <summary>
        /// Megabytes: MB
        /// </summary>
        Megabytes = 11,
        
        // --- weight ---
        
        /// <summary>
        /// Grams: g
        /// </summary>
        Grams = 12,
        
        /// <summary>
        /// Kilograms: kg
        /// </summary>
        Kilograms = 13,
        
        // --- force ---
        
        /// <summary>
        /// Nutons: N
        /// </summary>
        Nutons = 14,
        
        // --- frequency ---
        
        /// <summary>
        /// Hertz: Hz
        /// </summary>
        Hertz = 30,
        
        // --- general ---

        /// <summary>
        /// Units; u
        /// </summary>
        Units = 15,

        /// <summary>
        /// Multiplier; x
        /// </summary>
        Multiplier = 16,

        /// <summary>
        /// Percentage: %
        /// </summary>
        Percentage = 17,

        /// <summary>
        /// Degrees: \u00B0
        /// </summary>
        Degrees = 18,

        /// <summary>
        /// Radians: rad
        /// </summary>
        Radians = 19,

        /// <summary>
        /// Frames: frames
        /// </summary>
        Frames = 20,
        
        // --- 'unit' per second ---

        /// <summary>
        /// PerSecond: /s
        /// </summary>
        PerSecond = 21,

        /// <summary>
        /// UnitsPerSecond: u/s
        /// </summary>
        UnitsPerSecond = 22,

        /// <summary>
        /// DegreesPerSecond: \u00B0/s
        /// </summary>
        DegreesPerSecond = 23,

        /// <summary>
        /// RadiansPerSecond: rad/s
        /// </summary>
        RadiansPerSecond = 24,

        /// <summary>
        /// FramesPerSecond: fps
        /// </summary>
        FramesPerSecond = 25,
        
        // --- 'unit' per second squared ---

        /// <summary>
        /// PerSecondSquared: /s\u00B2
        /// </summary>
        PerSecondSquared = 26,

        /// <summary>
        /// UnitsPerSecondSquared: u/s\u00B2
        /// </summary>
        UnitsPerSecondSquared = 27,

        /// <summary>
        /// DegreesPerSecondSquared: \u00B0/s\u00B2
        /// </summary>
        DegreesPerSecondSquared = 28,

        /// <summary>
        /// RadiansPerSecondSquared: rad/s\u00B2
        /// </summary>
        RadiansPerSecondSquared = 29,
        
        // --- Custom ---
        
        /// <summary>
        /// Custom
        /// </summary>
        Custom = 31,
    }

    #endregion
    
} // namespace end
