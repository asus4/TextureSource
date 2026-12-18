#if !UNITY_6000_5_OR_NEWER
namespace Unity.Scripting.LifecycleManagement
{
    using System;

    // Stand-in for the attribute that Unity 6.5 added, so older Unity versions still compile.

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event, AllowMultiple = true)]
    internal sealed class NoAutoStaticsCleanupAttribute : Attribute { }
}
#endif // !UNITY_6000_5_OR_NEWER
