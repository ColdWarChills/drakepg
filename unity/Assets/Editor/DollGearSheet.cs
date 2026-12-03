using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Checks for the paper hero in the hero's gear (week plan job 4), drawn by the game's own code (DollPaint, DollPose,
    /// DollDress) without a play run: <see cref="Cells"/> writes stills for the sheets; in play mode
    /// <see cref="BagCheck"/> equips in the bag and reads the picture in the same frame, and <see cref="Clip"/> plays the
    /// bag and a fight for a recording (Drive.Record).
    /// </summary>
    public static class DollGearSheet
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        /// <summary>
        /// One picture per cell into `outDir` (cell name .png, the doll's whole picture) and cells.json (per cell: the
        /// feet spot, the near fist's sword pin and the weapon's angle, in the picture's texels, y up). `spec`: cells split
        /// by ';', each "name|class|gear,ids|move:time" (gear ids are put on in order, "-weapon" empties the hand; time
        /// a number of seconds, or raise / impact / end of the move).
        /// </summary>
        public static string Cells(string outDir, string spec)
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            var rig = DollHero.Rig(out var why);
            if (rig == null) return "no rig: " + why;
            Directory.CreateDirectory(outDir);
            var pad = DollGear.Reach(rig, Db.Data.Doll, Db.Data.Items.Where(i => i.IsWeapon), DollGear.HeroTexels(rig, Db.Class("warrior").Look));
            var paint = new DollPaint(rig, DollHero.Look, DollHero.Kit, pad);
            var json = new StringBuilder("[");
            var tex = new Texture2D(paint.W, paint.H, TextureFormat.RGBA32, false);
            try
            {
                var pose = new DollPose(rig);
                // one dressing for the one drawing, as in the game (it changes only what differs from the cell before)
                var dress = new DollDress(rig, Db.Data.Doll, paint, DollHero.Look, DollHero.Kit);
                var n = 0;
                foreach (var cell in spec.Split(';'))
                {
                    var parts = cell.Split('|');
                    if (parts.Length < 4) continue;
                    var p = Player.CreateNew("Sheet", parts[1]);
                    foreach (var slot in DollGear.ArmorSlots) p.Data.Equipment[slot] = null;
                    foreach (var id in parts[2].Split(',').Where(x => x.Length > 0))
                    {
                        if (id == "-weapon") { p.Data.Equipment["weapon"] = null; continue; }
                        // "id@tier": with a Sigil of that tier
                        var at = id.Split('@');
                        var g = p.MakeGear(at[0]);
                        if (at.Length > 1) g.Sigil = at[1];
                        p.Data.Gear.Add(g);
                        if (!p.Equip(g.Uid)) return "could not put on " + id;
                    }
                    dress.Dress(p);
                    // a Sigil's glow at its peak (the game pulses it: DollHero.Glow)
                    var sigil = dress.Sigil != null && Fx.SigilFx.TryGetValue(dress.Sigil, out var look) ? look : null;
                    paint.Glow(sigil != null ? rig.Weapon : -1, sigil != null ? Design.Hex(sigil.Glow) : default, sigil?.GlowPeak ?? 0,
                        new Vector2(3, 6) * DollGear.HeroTexels(rig, p.Look) / Figure.ArtHeight);
                    var mt = parts[3].Split(':');
                    var move = rig.Move(mt[0]);
                    if (move == null) return "no move " + mt[0];
                    var t = mt.Length < 2 ? 0 : mt[1] == "raise" ? move.raiseEnd : mt[1] == "impact" ? move.impact : mt[1] == "end" ? move.length
                        : float.Parse(mt[1], CultureInfo.InvariantCulture);
                    pose.Solve(move, t, null, 0, 0, 0);
                    paint.Draw(pose);
                    tex.SetPixels32(paint.Read());
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(outDir, parts[0] + ".png"), tex.EncodeToPNG());
                    var w = rig.Weapon;
                    var grip = pose.P[w] + paint.Target;
                    var hand = rig.IndexOf("hand_near");
                    json.Append(n++ > 0 ? "," : "").Append(Invariant($"{{\"name\":\"{parts[0]}\",\"feet\":[{paint.Target.x:0.0},{paint.Target.y:0.0}],\"grip\":[{grip.x:0.0},{grip.y:0.0}],\"hand\":[{(pose.P[hand] + paint.Target).x:0.0},{(pose.P[hand] + paint.Target).y:0.0}],\"angle\":{pose.A[w]:0.0},\"weapon\":\"{dress.Weapon?.Id}\",\"kits\":\"{string.Join("", dress.Kits.Select(k => k ?? "-"))}\"}}"));
                }
                json.Append("]");
                File.WriteAllText(Path.Combine(outDir, "cells.json"), json.ToString());
                return $"{n} cells into {outDir}";
            }
            finally
            {
                Object.DestroyImmediate(tex);
                paint.Dispose();
            }
        }

        static string Invariant(System.FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

        /// <summary>The bag's view (InventoryPanel.View) of the open bag, its Find and Primary (equip / take off), by reflection.</summary>
        static object bag;

        /// <summary>Open the bag over the room (play mode).</summary>
        public static string OpenBag()
        {
            var view = typeof(InventoryPanel).GetNestedType("View", BindingFlags.NonPublic);
            var p = Session.Player;
            bag = System.Activator.CreateInstance(view, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public, null,
                new object[] { p, "bag", "Inventory", new List<string>(), null, null }, CultureInfo.InvariantCulture);
            return bag != null ? "bag open" : "no bag";
        }

        /// <summary>Double-click a piece in the open bag (the bag's own equip / take off): `id` an item id in the bag or
        /// worn (worn: taken off).</summary>
        public static string Toggle(string id)
        {
            if (bag == null) return "no bag";
            var p = Session.Player;
            var gear = p.Data.Gear.FirstOrDefault(g => g.ItemId == id) ?? p.Data.Equipment.Values.FirstOrDefault(g => g?.ItemId == id);
            if (gear == null) return "no " + id;
            var entry = bag.GetType().GetMethod("Find", Any).Invoke(bag, new object[] { gear.Uid });
            if (entry == null) return "not in the bag: " + id;
            bag.GetType().GetMethod("Primary", Any).Invoke(bag, new[] { entry });
            return (p.Data.Equipment.Values.Contains(gear) ? "wearing " : "took off ") + id;
        }

        /// <summary>Give the hero these pieces (into the bag, not worn).</summary>
        public static string Give(string ids)
        {
            var p = Session.Player;
            foreach (var id in ids.Split(','))
            {
                var g = p.MakeGear(id);
                p.Data.Gear.Add(g);
            }
            return $"{p.Data.Gear.Count} pieces in the bag";
        }

        /// <summary>
        /// In play mode with the bag open: each id toggled in the bag (put on, or taken off when worn), the paper hero's
        /// picture read right after in the same frame; then fifty more changes (the first id on and off) and the live
        /// textures counted before and after. Reports per change: what changed in the picture and the frame.
        /// </summary>
        public static string BagCheck(string ids)
        {
            var d = DollHero.Shown;
            if (d == null || bag == null) return "no paper hero or no bag";
            var paint = typeof(DollHero).GetField("paint", Any).GetValue(d) as DollPaint;
            var log = new StringBuilder();
            var before = paint.Read();
            foreach (var id in ids.Split(','))
            {
                var frame = Time.frameCount;
                var what = Toggle(id);
                var after = paint.Read();
                int diff = 0;
                for (int i = 0; i < after.Length; i++)
                    if (Mathf.Abs(after[i].a - before[i].a) > 8 || Mathf.Abs(after[i].r - before[i].r) > 8 || Mathf.Abs(after[i].g - before[i].g) > 8) diff++;
                log.Append($"{what}: {diff} texels changed in frame {frame} (now {Time.frameCount}), kits {string.Join("", d.Dressed.Kits.Select(k => k ?? "-"))}, weapon {d.Dressed.Weapon?.Id}\n");
                before = after;
            }
            var first = ids.Split(',')[0];
            System.GC.Collect();
            var t0 = Resources.FindObjectsOfTypeAll<Texture>().Length;
            var c0 = d.Dressed.Changes;
            for (int k = 0; k < 50; k++) Toggle(first);
            System.GC.Collect();
            var t1 = Resources.FindObjectsOfTypeAll<Texture>().Length;
            log.Append($"50 changes ({d.Dressed.Changes - c0} dressed): live textures {t0} -> {t1}");
            return log.ToString();
        }

        /// <summary>
        /// For the clip (with Drive.Record running): the bag opened over the room, pieces put on and taken off one by
        /// one `every` s apart (`steps`: item ids, each toggled), the bag closed, then a fight with `monster` and the
        /// battle buttons pressed (`presses`: indexes, `gap` s apart once the menu is up).
        /// </summary>
        public static void Clip(string steps, float every, string monster, string zone, string room, string presses, float gap) =>
            GameRoot.I.StartCoroutine(ClipLoop(steps, every, monster, zone, room, presses, gap));

        public static string ClipLog = "";

        /// <summary>
        /// For `seconds` of game time, one line a frame into `file`: the frame, the time, what the paper hero is doing
        /// (DollHero.Doing) and the foe's HP as the battle shows it (it drops on the frame the damage number appears).
        /// </summary>
        public static void Watch(float seconds, string file) => GameRoot.I.StartCoroutine(WatchLoop(seconds, file));

        static IEnumerator WatchLoop(float seconds, string file)
        {
            var sb = new StringBuilder();
            var t0 = Time.time;
            while (Time.time - t0 < seconds)
            {
                var hp = Drive.Field("hpShown") as Dictionary<string, double>;
                var foe = hp != null && hp.TryGetValue("enemy", out var v) ? v : -1;
                sb.Append(Invariant($"{Time.frameCount} {Time.time - t0:0.000} {DollHero.Shown?.Doing?.Replace(' ', '_')} {foe:0.0}\n"));
                yield return null;
            }
            File.WriteAllText(file, sb.ToString());
            Debug.Log("drakepg paper hero watch: " + file);
        }

        static IEnumerator ClipLoop(string steps, float every, string monster, string zone, string room, string presses, float gap)
        {
            var log = new StringBuilder();
            float start = Time.time;
            void Note(string s) => log.Append($"{Time.time - start:0.00}s {s}\n");
            yield return new WaitForSeconds(0.6f);
            Note(OpenBag());
            yield return new WaitForSeconds(every);
            foreach (var id in steps.Split(','))
            {
                Note(Toggle(id));
                yield return new WaitForSeconds(every);
            }
            Drive.Close();
            Note("bag closed");
            yield return new WaitForSeconds(0.4f);
            Drive.Fight(monster, zone, room);
            Note("fight " + monster);
            foreach (var press in presses.Split(','))
            {
                // pressed as soon as the menu takes it (not while a turn plays), then `gap` s
                var waited = 0f;
                var done = false;
                while (!(done = Drive.Press(int.Parse(press))) && waited < 8) { yield return null; waited += Time.deltaTime; }
                Note($"press {press}: {done}");
                yield return new WaitForSeconds(gap);
            }
            ClipLog = log.ToString();
            Debug.Log("drakepg paper hero clip:\n" + ClipLog);
        }
    }
}
