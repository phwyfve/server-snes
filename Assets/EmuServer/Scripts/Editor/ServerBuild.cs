// Copyright 2019 Google LLC
// All Rights Reserved.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.IO;
using UnityEditor;

namespace Emu.Editor
{
    public class BatchBuild
    {

        [MenuItem("Build Tool/Build Windows Server")]
        public static void BuildServer()
        {
            string[] scenes = new[] { "Assets/EmuServer/Scenes/EmuServerScene.unity" };
            string dir = "Builds/EmuServer";

            Directory.CreateDirectory(dir);

            BuildPlayerOptions option = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = dir + "/EmuServer.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.EnableHeadlessMode
            };
            BuildPipeline.BuildPlayer(option);
        }

        [MenuItem("Build Tool/Build Linux Server")]
        public static void BuildLinuxServer()
        {
            string[] scenes = new[] { "Assets/EmuServer/Scenes/EmuServerScene.unity" };
            string dir = "Builds/EmuServerLinux";

            Directory.CreateDirectory(dir);

            BuildPlayerOptions option = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = dir + "/EmuServer_x64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.EnableHeadlessMode
            };
            BuildPipeline.BuildPlayer(option);
        }
    }
}

