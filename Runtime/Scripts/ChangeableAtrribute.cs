/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System;

namespace CustomUI
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
    public class Changeable : Attribute { }
    
    [AttributeUsage(AttributeTargets.Field)]
    public class ChangeableField : Attribute { }
}