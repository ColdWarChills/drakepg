using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Drakepg
{
    // The road's big monsters, cut from few sheets of flat paper (scripts/climb_foes.py, 2026-12-24, his "looks a bit AI ish"). Every piece of one is
    // drawn whole, also where another lies over it, and the pieces lie side by side on a sheet of their own (`mon_cut_<id>_parts`): no gap opens as they
    // swing. Where each stands, about which pin it turns and how far says Resources/Data/foes.json, which the script writes.
    public sealed partial class PaperMonster
    {
        static JObject sheets;
        // The sheet its pieces lie on, if it has one.
        Sprite loose;

        static JToken Sheet(string id)
        {
            if (sheets == null)
            {
                var file = Resources.Load<TextAsset>("Data/foes");
                sheets = file != null ? JObject.Parse(file.text) : new JObject();
            }
            return sheets["mon_" + id];
        }

        // What is the same for all of a kind, read once: nothing of it is ever changed, so all of them draw from the same list.
        sealed class Cuts { public Sprite On; public float Ratio, Stride, Reach, Arm, Over, Fine; public bool Floats; public Part[] Parts; }
        static readonly Dictionary<string, Cuts> read = new Dictionary<string, Cuts>();

        /// <summary>Its pieces from their own sheet. False: this one has none.</summary>
        bool CutRig()
        {
            if (!key.StartsWith("cut_", System.StringComparison.Ordinal)) return false;
            if (read.TryGetValue(key, out var had) && had.On != null && had.Ratio == aspect)
            {
                loose = had.On;
                stride = had.Stride;
                reach = had.Reach;
                ArmReach = had.Arm;
                floating = had.Floats;
                (over, fine) = (had.Over, had.Fine);
                parts.AddRange(had.Parts);
                Sorted();
                return true;
            }
            string name = "mon_" + key + "_parts";
            var of = Sheet(key);
            if (of == null || !Art.Has(name)) return false;
            loose = Art.Get(name);
            var on = Source(loose);
            stride = (float)of["stride"];
            reach = (float)of["reach"];
            ArmReach = (float)of["armReach"];
            floating = (bool)of["floating"];
            (over, fine) = ((float?)of["over"] ?? 0, (float?)of["fine"] ?? 1);
            foreach (var p in of["parts"])
            {
                if ((string)p["joint"] == "Trunk")
                {
                    parts.Add(new Part { Joint = Joint.Trunk, Pivot = At((float)p["pivot"][0], (float)p["pivot"][1]), OnHead = true, Hose = ReadHose(p) });
                    continue;
                }
                JToken at = p["at"], from = p["uv"], pin = p["pivot"];
                float x0 = (float)at[0], y0 = (float)at[1], x1 = (float)at[2], y1 = (float)at[3];
                float u0 = on.x + (float)from[0] * on.width, u1 = on.x + (float)from[2] * on.width, v0 = on.yMax - (float)from[1] * on.height, v1 = on.yMax - (float)from[3] * on.height;
                parts.Add(new Part
                {
                    Joint = (Joint)System.Enum.Parse(typeof(Joint), (string)p["joint"]), Pivot = At((float)pin[0], (float)pin[1]),
                    Pull = (float)p["pull"], Strike = (float)p["strike"], Sway = (float)p["sway"], OnHead = (string)p["on"] == "head", Face = (int?)p["face"] ?? -1,
                    Points = new[] { At(x0, y0), At(x1, y0), At(x1, y1), At(x0, y1) }, UV = new[] { V(u0, v0), V(u1, v0), V(u1, v1), V(u0, v1) },
                    Triangles = new[] { 0, 1, 2, 2, 3, 0 }
                });
            }
            read[key] = new Cuts { On = loose, Ratio = aspect, Stride = stride, Reach = reach, Arm = ArmReach, Over = over, Fine = fine, Floats = floating, Parts = parts.ToArray() };
            Sorted();
            return true;
        }

        // Which of its pieces the others sit on, where its hips are, and whether it has a trunk.
        void Sorted()
        {
            int legs = 0;
            foreach (var p in parts)
            {
                if (p.Joint == Joint.Head && !p.OnHead) neck ??= p;
                if (p.Hose != null) swing ??= new Swinging();
                if (p.Joint != Joint.Claw || p.Pivot.x >= 50 * aspect) continue;
                hips += p.Pivot;
                legs++;
            }
            if (legs > 1) hips /= legs;
        }
    }
}
