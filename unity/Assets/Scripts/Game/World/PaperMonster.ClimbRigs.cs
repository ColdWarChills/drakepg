namespace Drakepg
{
    // Climb 1's monsters painted for the paper look (`mon_climb_<id>`, scripts/climb_art.py). Their drawn legs stay:
    // each is cut out as its own piece and swings from the hip as the monster walks (no folded legs drawn by code), so
    // the brush line and washes are the same all over. Coordinates as in PaperMonster.Rigs.cs.
    public sealed partial class PaperMonster
    {
        // A drawn leg: a piece turning at the hip, swinging with the walk (sway), barely moved by a blow.
        void DrawnLeg(float hipX, float hipY, float swing, params int[] outline) =>
            Cut(Joint.Claw, hipX, hipY, 3, -4, swing, outline);

        bool ClimbRig()
        {
            switch (key)
            {
                case "climb_mossling":
                    Cut(Joint.Plume,53,15,-30,29,13, 38,0, 68,0, 66,16, 40,16);
                    Torso(0,0, 38,0, 40,15, 66,15, 68,0, 100,0, 100,78, 90,80, 81,86, 68,88, 61,88, 48,89, 36,87, 22,83, 10,78, 0,72);
                    DrawnLeg(29,84,14, 21,82, 37,82, 34,88, 33,95, 19,96, 20,88);
                    DrawnLeg(54,87,-14, 48,85, 61,85, 60,92, 61,98, 48,98, 49,90);
                    DrawnLeg(74,85,14, 68,83, 81,83, 80,90, 82,96, 68,96, 69,88);
                    Cut(Joint.Eye,64,45,6,-14,3, 38,34, 92,34, 92,57, 38,57);
                    return true;
                case "climb_bramble_bandit":
                    // The thief beast of 2026-12-22: short legs, a big tail, a thorn held out like a knife.
                    stride = 60;
                    ArmReach = .12f;
                    reach = 30;
                    Cut(Joint.Tail,29,77,16,-22,9, 8,49, 13,50, 16,56, 20,60, 24,65, 30,70, 32,80, 30,85, 20,87, 5,81, 0,75, 0,62, 4,55);
                    DrawnLeg(38,81,13, 30,79, 38,76, 44,78, 45,84, 43,89, 38,92, 34,94, 35,100, 23,100, 23,95, 29,91);
                    DrawnLeg(58,81,-13, 51,83, 57,79, 60,76, 64,78, 66,84, 64,88, 61,91, 66,91, 71,94, 71,96, 53,96, 53,91);
                    Torso(24,37, 28,37, 33,40, 38,39, 42,41, 56,42, 62,41, 66,40, 70,42, 70,49, 67,51, 66,58, 63,59, 63,64, 66,65,
                        67,70, 68,76, 66,77, 71,78, 71,81, 66,83, 62,78, 60,77, 57,80, 54,84, 52,88, 45,90, 44,86, 45,82, 43,78,
                        39,77, 35,79, 30,81, 25,79, 25,72, 29,70, 24,65, 23,56, 20,56, 21,50, 28,47, 26,43);
                    Cut(Joint.Head,46,42,-7,10,3, 30,0, 36,0, 42,8, 48,5, 52,9, 58,10, 66,3, 69,5, 69,15, 74,15, 76,24, 80,26, 80,32,
                        76,37, 70,39, 62,42, 57,43, 54,48, 46,45, 40,42, 33,39, 28,37, 22,33, 22,28, 24,22, 29,19);
                    // The forearm from the edge of the brambles, with the thorn: raised on the wind-up, chopped down on the blow.
                    Cut(Joint.Arm,58,61,-45,30,6, 55,57, 61,59, 69,59, 76,59, 80,53, 86,46, 92,47, 98,40, 100,40, 100,54, 96,60, 91,65,
                        85,65, 80,69, 76,67, 73,68, 66,68, 64,64, 55,63);
                    return true;
                case "climb_thornback_boar":
                    stride = 57;
                    // The far legs behind the body, the near ones over it; each pair swings against the other.
                    DrawnLeg(27,72,-12, 21,70, 33,70, 31,80, 29,87, 35,93, 34,97, 27,97, 24,88, 22,80);
                    DrawnLeg(65,72,12, 59,70, 70,70, 71,85, 73,93, 72,98, 64,98, 63,88, 61,80);
                    Cut(Joint.Tail,14,38,-24,34,13, 0,32, 15,32, 16,42, 10,64, 0,64);
                    Torso(12,30, 20,22, 40,8, 60,0, 72,0, 76,14, 70,22, 66,48, 70,72, 62,73, 52,75, 36,73, 22,73, 12,75, 10,60, 11,45);
                    DrawnLeg(15,72,12, 10,68, 22,68, 20,80, 19,90, 21,96, 18,98, 12,98, 11,88, 10,78);
                    DrawnLeg(57,72,-12, 52,70, 62,70, 61,82, 60,92, 62,98, 54,99, 53,90, 52,80);
                    // The head dips for the charge and tosses the tusks up on the hit.
                    Cut(Joint.Head,72,48,23,-14,5, 70,22, 76,14, 86,16, 92,36, 100,56, 100,80, 78,80, 70,72, 66,48);
                    return true;
                case "climb_ash_imp":
                    stride = 77;
                    reach = 24;
                    Cut(Joint.Wing,38,42,0,8,2, 10,34, 40,34, 40,50, 38,62, 26,66, 14,58, 10,46);
                    Cut(Joint.Tail,40,75,18,-32,11, 0,58, 16,58, 18,72, 40,72, 42,78, 30,82, 12,84, 0,80);
                    DrawnLeg(40,72,13, 34,70, 46,70, 45,82, 42,92, 44,99, 30,99, 31,90, 34,82);
                    Torso(30,36, 68,36, 66,48, 63,56, 62,70, 56,74, 46,76, 36,74, 32,60, 30,48);
                    DrawnLeg(53,72,-13, 48,70, 60,70, 62,82, 66,88, 78,90, 76,97, 56,98, 55,88, 50,80);
                    Cut(Joint.Head,48,38,-20,12,6, 7,10, 30,0, 50,4, 70,0, 88,12, 84,28, 70,38, 55,42, 40,42, 26,34, 14,26);
                    // The clawed hand reaching forward: pulled up on the wind-up, raked down on the blow.
                    Cut(Joint.Arm,61,43,-35,40,8, 58,40, 66,42, 74,56, 86,60, 100,60, 100,72, 86,74, 78,70, 70,63, 62,52);
                    return true;
                case "climb_mire_toad":
                    stride = 40;
                    reach = 54;
                    Torso(0,20, 10,22, 20,10, 30,0, 92,0, 94,28, 90,42, 84,48, 80,48, 58,46, 58,56, 74,62, 70,66, 60,70, 42,72, 30,72,
                        15,70, 2,72, 0,60);
                    DrawnLeg(7,68,12, 0,66, 13,66, 12,80, 10,90, 14,95, 12,99, 0,99);
                    DrawnLeg(23,70,-12, 17,68, 30,68, 29,82, 30,90, 33,95, 30,98, 18,97, 19,88, 18,78);
                    DrawnLeg(48,70,12, 40,68, 55,68, 54,80, 53,90, 57,95, 55,98, 43,97, 44,88, 42,78);
                    DrawnLeg(73,65,-12, 66,62, 80,62, 80,80, 79,90, 83,95, 80,98, 68,97, 69,88, 67,76);
                    // The tongue shoots out on the blow.
                    Cut(Joint.Tongue,58,50,-8,-13,4, 56,44, 80,48, 92,46, 100,50, 100,66, 88,66, 74,62, 58,56);
                    return true;
                case "climb_barkshell_beetle":
                    stride = 54;
                    Torso(0,0, 86,0, 88,30, 86,44, 82,48, 76,52, 74,60, 74,72, 66,76, 60,73, 54,72, 40,74, 27,73, 18,72, 0,70);
                    DrawnLeg(22,71,10, 17,70, 27,70, 25,76, 14,86, 11,92, 10,96, 0,97, 1,91, 7,88, 10,83, 15,76);
                    DrawnLeg(37,68,-10, 34,67, 41,67, 38,74, 35,84, 34,92, 32,95, 26,99, 25,95, 31,88, 32,80, 35,72);
                    DrawnLeg(56,67,10, 53,66, 59,66, 58,74, 59,82, 62,90, 70,92, 70,99, 60,97, 56,90, 55,80, 54,72);
                    DrawnLeg(66,72,-10, 64,70, 70,70, 76,78, 80,86, 90,87, 90,93, 80,92, 77,88, 72,80, 66,76);
                    // The horned head drops for the ram and flicks the horn up on the hit.
                    Cut(Joint.Head,79,60,19,-14,4, 76,52, 82,48, 86,47, 90,52, 94,46, 95,38, 100,36, 100,62, 96,75, 92,84, 84,82, 80,78,
                        74,72, 74,60);
                    return true;
                case "climb_spark_wisp":
                    floating = true;
                    Cut(Joint.Flame,47,63,25,-35,7, 0,56, 20,60, 40,60, 55,62, 68,68, 70,100, 0,100);
                    Torso(0,0, 100,0, 100,70, 68,68, 55,62, 40,60, 20,60, 0,56);
                    return true;
                case "climb_thornheart":
                    stride = 64;
                    reach = 40;
                    ArmReach = .06f;
                    // Every piece goes on under the one drawn over it: cut on one line, a gap opens as it swings. The outline runs
                    // outside the horns and thorns.
                    DrawnLeg(20,80,6, 13,76, 28,76, 29,83, 28,88, 26,90, 25,94, 28,96, 31,98, 31,100, 12,100, 12,96, 11,92, 10,88, 12,84);
                    Torso(0,50, 1,30, 8,16, 11,17, 14,20, 16,12, 20,11, 22,16, 27,18, 32,23, 36,29, 41,33, 52,36, 60,30, 62,31, 64,40, 64,44,
                        60,46, 60,50, 61,56, 62,64, 68,72, 72,76, 71,86, 62,87, 51,87, 51,83, 36,83, 36,87, 28,87, 28,82, 8,82, 3,70, 0,60);
                    DrawnLeg(46,82,-6, 35,83, 38,80, 50,80, 51,86, 58,86, 58,92, 62,94, 67,98, 67,100, 37,100, 36,94, 34,93, 34,88);
                    Cut(Joint.Head,42,32,-12,14,4, 20,10, 24,4, 34,0, 44,0, 58,8, 62,20, 58,28, 57,31, 52,36, 40,34, 30,28, 22,22);
                    // The long root arm reaching forward: lifted on the wind-up, slammed down on the blow.
                    Cut(Joint.Arm,60,50,-30,35,6, 56,48, 61,46, 64,47, 74,47, 84,54, 89,59, 89,66, 97,68, 100,73, 100,80, 92,84, 84,84, 76,80,
                        68,72, 62,64, 56,58);
                    return true;
                // Climb 2 (2026-12-20): simpler rigs, no fine cut: the body bobs and leans, the legs swing as blocks
                // cut on one line under the belly, a head (or a blade arm) carries the blow.
                case "climb_bog_lurker":
                    stride = 57;
                    DrawnLeg(26,72,-12, 21,71, 33,71, 33,95, 21,95);
                    DrawnLeg(39,72,12, 33,71, 46,71, 46,95, 33,95);
                    Torso(0,18, 25,10, 45,4, 58,4, 58,71, 10,71, 10,92, 0,92);
                    DrawnLeg(15,72,12, 10,71, 21,71, 21,95, 10,95);
                    DrawnLeg(51,72,-12, 46,71, 58,71, 58,100, 46,100);
                    // The long jaw snaps forward on the blow.
                    Cut(Joint.Head,60,45,-18,11,4, 58,4, 82,6, 100,48, 100,85, 70,85, 58,71);
                    return true;
                case "climb_sunken_revenant":
                    // The wide drowned armour of 2026-12-22. Its blade arm hangs under the far shoulder plate (drawn before the
                    // body), the near arm between the body and the near plate.
                    stride = 55;
                    ArmReach = .12f;
                    reach = 30;
                    Cut(Joint.Arm,68,35,-36,26,5, 64,32, 73,33, 77,40, 82,50, 84,50, 88,52, 97,38, 100,39, 100,53, 89,64, 88,69, 82,72,
                        76,74, 72,72, 72,66, 68,60, 65,54, 64,40);
                    DrawnLeg(25,75,12, 22,71, 30,72, 32,77, 31,90, 32,100, 16,100, 18,85, 20,81, 22,78);
                    DrawnLeg(53,75,-12, 46,76, 57,70, 59,80, 59,91, 63,95, 63,98, 46,98, 45,88);
                    Torso(21,30, 28,13, 31,14, 35,22, 51,22, 53,14, 51,11, 54,4, 62,3, 69,9, 73,18, 75,30, 73,35, 67,35, 66,45, 68,60,
                        67,72, 64,72, 63,61, 60,67, 57,73, 52,78, 45,82, 36,81, 31,78, 28,74, 22,71, 22,45);
                    Cut(Joint.Claw,12,37,4,-24,3, 3,34, 16,35, 23,38, 23,71, 22,78, 20,80, 19,83, 14,85, 9,84, 5,81, 3,71, 0,62, 0,44);
                    Torso(1,35, 2,25, 2,17, 6,9, 13,3, 16,3, 24,4, 28,9, 30,17, 29,27, 25,34, 20,39, 12,41, 5,38);
                    Cut(Joint.Head,43,25,-6,9,3, 29,14, 30,9, 35,2, 40,0, 46,0, 51,6, 54,12, 54,20, 51,25, 44,28, 36,25, 31,20);
                    return true;
                case "climb_bogmother":
                    stride = 40;
                    // The far legs under the belly's edge, the near one over it.
                    DrawnLeg(31,85,7, 27,80, 37,80, 38,87, 39,92, 41,96, 41,98, 30,98, 30,93, 26,90, 25,84);
                    DrawnLeg(62,85,7, 53,82, 70,82, 72,84, 70,90, 67,95, 70,98, 70,100, 60,100, 54,97, 54,93, 51,87);
                    Torso(0,0, 100,0, 100,84, 71,84, 62,86, 54,87, 38,87, 32,86, 26,84, 0,84);
                    DrawnLeg(43,85,-7, 37,80, 48,80, 49,87, 49,94, 52,98, 52,100, 41,100, 41,94, 38,87);
                    return true;
                case "climb_stormscale_drakeling":
                    stride = 84;
                    Torso(0,18, 20,18, 48,20, 52,36, 68,34, 70,20, 100,20, 100,100, 0,100);
                    // The long neck and beak strike forward.
                    Cut(Joint.Head,60,34,-24,35,4, 20,0, 100,0, 100,20, 70,20, 68,34, 52,36, 48,20, 20,18);
                    return true;
                case "climb_volt_eel":
                    floating = true;
                    reach = 43;
                    Torso(0,0, 62,0, 62,65, 100,65, 100,100, 0,100);
                    Cut(Joint.Head,64,40,-17,21,8, 62,0, 100,0, 100,65, 62,65);
                    return true;
                case "climb_stormcoil":
                    floating = true;
                    reach = 42;
                    Torso(0,0, 48,0, 48,22, 55,28, 62,38, 100,38, 100,100, 0,100);
                    Cut(Joint.Head,54,30,-21,26,9, 48,0, 100,0, 100,38, 62,38, 55,28, 48,22);
                    return true;
                // Climb 2's own toad and wisp (2026-12-22).
                case "climb_mire_toad_2":
                    stride = 40;
                    reach = 54;
                    // The two far legs behind the body, the near ones over it.
                    DrawnLeg(24,79,-12, 19,76, 29,76, 27,82, 25,87, 28,90, 31,94, 31,97, 20,97, 20,89, 19,85);
                    DrawnLeg(66,74,-12, 61,73, 70,67, 71,80, 71,90, 76,89, 79,95, 78,97, 68,97, 66,90, 62,82);
                    Torso(0,30, 10,29, 19,14, 25,14, 31,9, 34,0, 41,5, 41,18, 50,10, 60,10, 63,7, 71,5, 71,16, 83,16, 90,23, 90,46, 85,53,
                        83,53, 80,49, 74,49, 72,55, 75,60, 70,68, 64,76, 56,79, 50,80, 49,76, 41,76, 41,80, 31,81, 20,79, 16,76, 15,72, 3,72,
                        3,60, 0,58);
                    DrawnLeg(9,68,12, 3,64, 15,64, 16,76, 10,82, 8,88, 12,93, 12,99, 0,99, 0,94, 2,88, 1,75);
                    DrawnLeg(45,70,12, 40,67, 49,67, 50,78, 51,91, 55,91, 59,96, 58,100, 46,100, 45,93, 41,87, 39,82);
                    // The tongue shoots out on the blow.
                    Cut(Joint.Tongue,60,47,-8,-9,4, 55,45, 66,44, 77,45, 82,49, 84,54, 90,59, 94,58, 91,51, 94,46, 100,50, 100,60, 96,66,
                        90,68, 83,66, 77,61, 73,56, 68,52, 55,48);
                    return true;
                case "climb_spark_wisp_2":
                    floating = true;
                    // Four tendrils, each from its own root: two behind the cloud, two over its edge.
                    Cut(Joint.Flame,52,76,14,-18,6, 40,93, 44,82, 49,78, 50,74, 54,74, 53,79, 48,83, 47,90, 41,94);
                    Cut(Joint.Flame,61,75,12,-20,6, 51,100, 51,96, 59,90, 59,83, 60,73, 63,73, 63,79, 65,84, 64,90, 56,95, 54,100);
                    Torso(0,0, 100,0, 100,82, 70,82, 68,75, 62,78, 55,78, 49,79, 43,78, 40,75, 34,75, 31,70, 26,70, 21,65, 0,65);
                    Cut(Joint.Flame,24,67,14,-20,7, 0,85, 0,79, 8,70, 14,68, 20,66, 23,65, 26,67, 22,70, 21,74, 14,74, 10,80, 7,83, 2,86);
                    Cut(Joint.Flame,38,70,12,-18,6, 41,67, 41,70, 37,73, 37,78, 38,84, 30,86, 26,87, 25,94, 16,99, 13,98, 14,94, 20,92,
                        20,84, 26,80, 33,80, 32,74, 35,69, 38,67);
                    return true;
                // Climb 3 (2026-12-20), the same simple rigs: legs as two blocks (hind pair, fore pair) under the belly.
                case "climb_drift_wolf":
                    stride = 80;
                    DrawnLeg(22,60,10, 10,60, 32,60, 32,100, 10,100);
                    Torso(0,0, 70,0, 70,58, 100,58, 100,100, 75,100, 75,60, 45,60, 45,100, 32,100, 32,60, 10,60, 10,100, 0,100);
                    DrawnLeg(60,60,-10, 45,60, 75,60, 75,100, 45,100);
                    Cut(Joint.Head,72,40,-22,13,4, 70,0, 100,0, 100,58, 70,58);
                    return true;
                case "climb_crag_ram":
                    stride = 55;
                    DrawnLeg(20,72,10, 5,72, 36,72, 36,100, 5,100);
                    Torso(0,0, 52,0, 52,45, 60,60, 70,72, 48,72, 48,100, 36,100, 36,72, 5,72, 5,100, 0,100);
                    DrawnLeg(62,72,-10, 48,72, 76,72, 76,100, 48,100);
                    // The horns drop for the charge and toss up on the hit.
                    Cut(Joint.Head,58,45,26,-19,6, 52,0, 100,0, 100,72, 70,72, 60,60, 52,45);
                    return true;
                case "climb_ember_salamander":
                    stride = 45;
                    DrawnLeg(34,78,12, 10,78, 44,78, 44,100, 10,100);
                    Torso(0,0, 57,0, 57,78, 0,78);
                    DrawnLeg(62,78,-12, 44,78, 100,78, 100,100, 44,100);
                    Cut(Joint.Head,58,60,-23,14,5, 57,0, 100,0, 100,78, 57,78);
                    return true;
                case "climb_old_snowmaw":
                    stride = 55;
                    DrawnLeg(16,72,8, 0,72, 32,72, 32,100, 0,100);
                    Torso(0,0, 75,0, 75,72, 48,72, 48,100, 32,100, 32,72, 0,72);
                    DrawnLeg(62,72,-8, 48,72, 80,72, 80,100, 48,100);
                    Cut(Joint.Head,77,40,-20,14,4, 75,0, 100,0, 100,72, 75,72);
                    return true;
                case "climb_glacier_golem":
                    // The ice golem of 2026-12-22: the far fist held out comes from behind the chest, the near arm hangs over it.
                    stride = 55;
                    reach = 40;
                    ArmReach = .06f;
                    // The heavy fist reaching forward: lifted on the wind-up, slammed down on the blow.
                    Cut(Joint.Arm,71,44,-34,30,5, 68,33, 72,33, 74,29, 77,42, 81,40, 92,44, 100,49, 100,56, 96,71, 85,72, 73,66, 68,58);
                    DrawnLeg(31,74,9, 26,70, 37,72, 37,85, 35,98, 26,100, 19,97, 22,81, 25,79);
                    DrawnLeg(55,74,-9, 48,72, 60,70, 64,79, 64,91, 66,95, 54,97, 49,94, 50,83);
                    Torso(17,19, 28,17, 27,12, 31,7, 35,13, 42,15, 44,36, 47,38, 69,38, 71,33, 71,58, 65,60, 63,72, 50,75, 37,74, 24,71,
                        23,62, 19,61, 19,52, 23,40, 21,33, 17,33);
                    Cut(Joint.Head,54,38,-8,11,3, 36,2, 44,0, 62,0, 72,10, 72,30, 70,40, 62,42, 45,42, 39,35, 37,22, 35,12);
                    Cut(Joint.Claw,17,37,14,-34,7, 11,33, 12,24, 17,28, 22,33, 24,40, 20,52, 21,62, 22,76, 16,83, 7,83, 2,71, 0,49, 5,46);
                    return true;
                case "climb_vent_wyrmling":
                    stride = 45;
                    DrawnLeg(15,82,8, 0,82, 36,82, 36,100, 0,100);
                    Torso(0,0, 100,0, 100,30, 72,30, 72,82, 0,82);
                    DrawnLeg(58,82,-8, 36,82, 100,82, 100,100, 36,100);
                    Cut(Joint.Head,74,60,12,-25,6, 72,30, 100,30, 100,82, 72,82);
                    return true;
                case "climb_gust_sprite":
                    floating = true;
                    reach = 29;
                    Torso(0,55, 100,55, 100,100, 0,100);
                    Cut(Joint.Head,55,52,-11,14,3, 0,0, 100,0, 100,55, 0,55);
                    return true;
                case "climb_rime_acolyte":
                    // The frost owl of 2026-12-22: it waddles on its own two feet, the head turns on the ruff.
                    stride = 40;
                    reach = 35;
                    DrawnLeg(30,90,22, 27,89, 33,89, 35,94, 38,96, 38,98, 33,100, 28,98, 21,99, 22,94, 27,94);
                    DrawnLeg(45,90,-22, 42,89, 47,89, 49,94, 55,96, 55,98, 50,99, 45,98, 38,98, 39,94, 43,94);
                    Torso(0,94, 2,80, 6,65, 9,54, 14,50, 20,48, 55,48, 59,51, 59,72, 58,83, 52,91, 47,94, 36,94, 28,94, 22,94, 15,96,
                        14,91, 4,94);
                    Cut(Joint.Head,36,54,-7,10,3, 8,10, 20,12, 30,19, 41,20, 41,14, 46,16, 52,23, 56,30, 57,42, 61,50, 59,54, 56,58, 50,64,
                        45,61, 40,62, 34,59, 28,55, 20,53, 13,55, 8,54);
                    // The wing holding the snowflake staff: tipped back on the wind-up, thrust forward on the cast.
                    Cut(Joint.Arm,61,57,-18,24,4, 58,51, 64,50, 72,44, 72,0, 100,0, 100,68, 75,72, 68,100, 62,100, 62,90, 67,75, 58,76, 59,62);
                    return true;
                case "climb_frostbinder":
                    floating = true;
                    reach = 44;
                    Torso(0,30, 62,30, 62,48, 70,50, 70,85, 100,85, 100,100, 0,100);
                    Cut(Joint.Head,45,29,-14,17,4, 28,0, 62,0, 62,30, 28,30);
                    Cut(Joint.Arm,64,42,-22,26,4, 62,10, 100,10, 100,85, 70,85, 70,50, 62,48);
                    return true;
                default: return false;
            }
        }
    }
}
