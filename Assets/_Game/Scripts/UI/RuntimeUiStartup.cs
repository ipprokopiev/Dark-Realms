using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace DarkRealms
{
    internal static class RuntimeUiStartup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void InitializeToolkit()
        {
            // Initialize the UI Toolkit style-name cache before Unity loads the first scene.
            RuntimeHelpers.RunClassConstructor(typeof(VisualElement).TypeHandle);
            RuntimeHelpers.RunClassConstructor(typeof(UIDocument).TypeHandle);
        }
    }
}
