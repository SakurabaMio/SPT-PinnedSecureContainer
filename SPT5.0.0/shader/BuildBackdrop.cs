using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildBackdrop
{
    public static void Build()
    {
        const string path = "Assets/Backdrop.shader";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
        if (shader == null || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Backdrop shader import failed. Check the Unity log.");

        var build = new AssetBundleBuild { assetBundleName = "psc-backdrop", assetNames = new[] { path } };
        Directory.CreateDirectory("Bundles");
        var result = BuildPipeline.BuildAssetBundles("Bundles", new[] { build },
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
            BuildTarget.StandaloneWindows64);
        if (result == null || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Backdrop bundle compilation failed.");
    }
}
