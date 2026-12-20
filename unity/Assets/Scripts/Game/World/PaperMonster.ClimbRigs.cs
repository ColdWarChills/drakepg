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
                    stride = 88;
                    ArmReach = .12f;
                    reach = 30;
                    DrawnLeg(35,63,13, 30,62, 41,62, 36,75, 28,84, 22,92, 20,100, 4,100, 6,94, 12,86, 17,78, 24,70);
                    Torso(10,30, 24,24, 30,22, 40,30, 52,30, 54,31, 53,40, 51,48, 53,58, 56,68, 59,78, 58,84, 40,86, 26,85,
                        12,84, 4,82, 7,72, 12,66, 10,50);
                    DrawnLeg(54,51,-13, 51,46, 60,50, 70,66, 73,78, 78,80, 79,92, 90,95, 90,100, 67,100, 67,92, 66,82, 59,78, 56,68, 53,58);
                    Cut(Joint.Head,45,27,-6,9,3, 24,0, 58,0, 58,24, 52,31, 40,31, 30,24, 24,8);
                    // The blade arm held out in front: raised on the wind-up, chopped down on the blow.
                    Cut(Joint.Arm,55,33,-45,30,6, 53,30, 60,34, 66,42, 72,46, 78,52, 100,58, 100,65, 85,64, 76,61, 68,58, 62,49, 56,42, 52,36);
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
                    DrawnLeg(20,82,8, 10,80, 30,80, 29,90, 30,99, 12,99, 11,90);
                    Torso(0,50, 2,30, 14,18, 22,22, 30,28, 40,34, 52,36, 60,32, 64,40, 60,46, 56,48, 56,58, 62,64, 68,72, 71,86, 62,87, 60,82,
                        36,82, 30,80, 10,80, 4,70);
                    DrawnLeg(46,84,-8, 36,82, 60,82, 62,92, 66,99, 38,99, 37,90);
                    Cut(Joint.Head,42,32,-12,14,4, 20,10, 30,4, 44,0, 58,8, 62,20, 60,32, 52,36, 40,34, 30,28, 22,22);
                    // The long root arm reaching forward: lifted on the wind-up, slammed down on the blow.
                    Cut(Joint.Arm,60,50,-30,35,6, 56,48, 64,46, 72,56, 80,60, 86,68, 98,72, 100,80, 92,84, 84,84, 76,80, 68,72, 62,64, 56,58);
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
                    stride = 80;
                    ArmReach = .12f;
                    reach = 30;
                    DrawnLeg(26,72,12, 10,72, 37,72, 37,100, 10,100);
                    Torso(0,20, 62,20, 62,36, 42,36, 42,48, 100,56, 100,70, 48,70, 48,100, 37,100, 37,72, 10,72, 10,100, 0,100);
                    DrawnLeg(58,70,-12, 48,70, 100,70, 100,100, 48,100);
                    Cut(Joint.Head,38,20,-6,9,3, 10,0, 62,0, 62,20, 10,20);
                    // The rusty blade held out in front: raised on the wind-up, chopped down on the blow.
                    Cut(Joint.Arm,42,40,-45,30,6, 42,36, 62,36, 100,42, 100,56, 42,48);
                    return true;
                case "climb_bogmother":
                    stride = 40;
                    DrawnLeg(35,86,8, 20,86, 50,86, 50,100, 20,100);
                    Torso(0,0, 100,0, 100,86, 0,86);
                    DrawnLeg(65,86,-8, 50,86, 80,86, 80,100, 50,100);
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
                    stride = 60;
                    reach = 40;
                    ArmReach = .06f;
                    DrawnLeg(22,78,8, 0,78, 42,78, 42,100, 0,100);
                    Torso(0,0, 100,0, 100,42, 62,42, 62,78, 0,78);
                    DrawnLeg(62,78,-8, 42,78, 100,78, 100,100, 42,100);
                    // The heavy fists reaching forward: lifted on the wind-up, slammed down on the blow.
                    Cut(Joint.Arm,64,48,-30,35,6, 62,42, 100,42, 100,78, 62,78);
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
                    floating = true;
                    reach = 35;
                    Torso(0,33, 70,33, 70,58, 76,72, 100,72, 100,100, 0,100);
                    Cut(Joint.Head,40,32,-11,12,3, 10,0, 70,0, 70,33, 10,33);
                    // The crystal staff thrust forward on the cast.
                    Cut(Joint.Arm,72,50,-33,34,4, 70,25, 100,25, 100,72, 76,72, 70,58);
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
