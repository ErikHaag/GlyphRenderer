using Quintessential;
using Quintessential.Settings;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;
using PartType = class_139;

namespace GlyphRenderer;

public class MainClass : QuintessentialMod
{
    const string LogPrefix = "Glyph Renderer: ";


    public override void Load()
    {
        // first, acknowledge your existence, also hooking and detouring into GameLogic.orig_method_942() is possible.
        Logger.Log(LogPrefix + "Loaded!");
        Settings = new MySettings();
    }

    public static Puzzle dummyPuzzle;

    public override void PostLoad()
    {
        dummyPuzzle = new()
        {
            field_2766 = "dummy",
            field_2767 = class_134.method_253("dummy", string.Empty),
            EngineConduits = new class_117[]
            {
                new(0, 0, 1, 0, new HexIndex[] {new(0,0)})
            }
        };

        // third, follow through with various hand-offs
    }

    public override void Unload()
    {
        // lastly, remove all the hooks you made in LoadPuzzleContent
    }

    public override Type SettingsType => typeof(MySettings);

    public class MySettings
    {

        [YamlIgnore]
        [SettingsLabel("Dump Glyph Textures")]
        public SettingsButton Button = () => DumpGlyphs();
    }

    private static void DumpGlyphs()
    {
        string outDirPath = Path.Combine(QuintessentialLoader.PathModSaves, "GlyphRenderer", "GlyphDump");
        try
        {
            DirectoryInfo outDir = Directory.CreateDirectory(outDirPath);
            foreach (FileInfo item in outDir.GetFiles())
            {
                if (item.Extension == ".png")
                {
                    item.Delete();
                }
            }
        }
        catch
        {
            Logger.Log($"Could not create directory \"{outDirPath}\"");
            return;
        }

        Solution solution = Solution.method_1957(dummyPuzzle, "dummySolve");
        var method1996 = typeof(SolutionEditorBase).GetMethod("method_1996", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        int failCount = 0;
        foreach (PartType partType in class_191.field_1785)
        {
            Part part;
            if (partType.field_1543)
            {
                // special case for pipes (aka conduits)
                IEnumerable<Part> pipes = solution.method_1937().Where((p) => p.method_1159().field_1543);
                if (pipes.Any())
                {
                    part = pipes.First();
                }
                else
                {
                    continue;
                }
            }
            else
            {
                part = new(partType, false);
                solution.method_1939(part, new(0, 0));
            }
            Bounds2 bounds = new();
            foreach (HexIndex hex in partType.field_1540)
            {
                bounds = bounds.UnionedWith(class_187.field_1742.method_492(hex));
            }

            foreach (HexRotation rotation in partType.field_1534)
            {
                bounds = bounds.UnionedWith(class_187.field_1742.method_492(new HexIndex(1, 0).Rotated(rotation)));
            }

            foreach (KeyValuePair<HexIndex, AtomType> atoms in partType.field_1544)
            {
                bounds = bounds.UnionedWith(class_187.field_1742.method_492(atoms.Key));
            }

            bounds = bounds.Expanded(100, 100);
            Vector2 origin = -bounds.TopLeft;
            Index2 textureSize = bounds.Size.CeilingToInt();
            bool success = true;
            RenderTargetHandle renderTarget = new(textureSize);
            class_95 class95 = renderTarget.method_1352(out var flag);
            if (flag)
            {

                using (class_226.method_597(class95, Matrix4.method_1074(new Vector3(1, -1, 1)))) // need to flip Y, otherwise stuff is drawn upside
                {
                    class_226.method_600(Color.Transparent);
                    try
                    {
                        SolutionEditorScreen ses = new(solution, class_238.field_1992.field_970, class_238.field_1991.field_1830);
                        method1996.Invoke(ses, new object[] { part, origin });
                    }
                    catch (Exception ex)
                    {
                        Logger.Log($"An exception was thrown while attempting to render {partType.field_1528}");
                        Logger.Log(ex.ToString());
                        failCount++;
                        success = false;
                    }
                }
            }
            if (!partType.field_1543)
            {
                solution.method_1940(part);
            }
            class_256 texture = (flag && success) ? renderTarget.method_1351().field_937 : class_238.field_1989.field_72;
            var fileName = partType.field_1528;
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                fileName = fileName.Replace(c, '_').Replace("__", "_");
            }
            Renderer.method_1313(texture).method_735(Path.Combine(outDirPath, fileName) + ".png");

        }
        solution.method_1967();
        UI.OpenScreen(new NoticeScreen("Part Dump", $"Textures are in \"{outDirPath.Replace('\\', '/')}\", with {failCount} failures."));
    }
}