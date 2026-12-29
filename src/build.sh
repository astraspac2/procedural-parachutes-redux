#!/bin/sh
# builds ClothChutes.dll into the staging folder (NOT into the game)
cd "$(dirname "$0")"; M="C:/Program Files (x86)/Steam/steamapps/common/Kerbal Space Program/KSP_x64_Data/Managed"; S="../../ksp/ClothChutes"; mkdir -p $S/Plugins $S/Textures
R=""; for d in mscorlib System System.Core Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.AnimationModule UnityEngine.UI UnityEngine.IMGUIModule UnityEngine.TextRenderingModule; do [ -f "$M/$d.dll" ] && R="$R -r:$d.dll"; done
/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe -nologo -noconfig -nostdlib+ -optimize+ -unsafe -warn:2 -target:library "-lib:$M" "-out:$S/Plugins/ClothChutes.dll" $R ClothCore.cs ClothSkin.cs ClothChutes.cs && ls -la $S/Plugins
