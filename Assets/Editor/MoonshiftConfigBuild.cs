using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

public static class MoonshiftConfigBuild
{
    [PostProcessBuild]
    static void CopyConfig(BuildTarget target,string playerPath)
    {
        if(target!=BuildTarget.StandaloneWindows64)return;
        var source=Path.Combine(Directory.GetParent(Application.dataPath).FullName,MoonConfig.FileName);
        var targetConfig=Path.Combine(Path.GetDirectoryName(playerPath),MoonConfig.FileName);
        if(File.Exists(source)&&!File.Exists(targetConfig))File.Copy(source,targetConfig,false);
    }
}
