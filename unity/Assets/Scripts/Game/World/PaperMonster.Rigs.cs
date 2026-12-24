namespace Drakepg
{
    // Coordinates are pins and cut lines on the original right-facing prints, measured from top left.
    // The three angles of a cut are anticipation, contact, and alternating arm swing in degrees.
    public sealed partial class PaperMonster
    {
        void Rig()
        {
            switch (key)
            {
                case "bramble_bandit":
                    stride = 88;
                    ArmReach = .15f;
                    reach = 39;
                    Leg(43,54,23,6,0x382a39,0,Shoe.Boot);
                    Leg(52,54,75,6,0x423045,.5f,Shoe.Boot,true);
                    Cut(Joint.Claw,63,29,-24,42,-25, 59,29, 74,25, 89,60, 76,60, 65,47);
                    Torso(25,21, 43,16, 73,24, 62,45, 70,51, 56,60, 35,58, 24,55, 34,43, 36,34, 24,30);
                    Cut(Joint.Head,54,24,-6,9,3, 29,0, 85,0, 79,22, 72,29, 60,35, 40,27, 24,25);
                    Cut(Joint.Arm,35,26,34,-84,26, 13,38, 28,25, 40,23, 45,29, 25,42);
                    Cut(Joint.Elbow,21,39,24,-100,24, 8,37, 28,34, 29,41, 18,55, 9,55);
                    Cut(Joint.Weapon,16,54,-109,-27,13, 3,50, 20,51, 24,55, 65,73, 65,77, 20,62, 3,58);
                    break;
                case "thornback_boar":
                    stride = 57;
                    Leg(17,68,16,7,0x34281c,0,Shoe.Hoof,false,-1);
                    Leg(29,69,32,6,0x352919,.5f,Shoe.Hoof,true,-1);
                    Leg(50,68,50,6,0x332615,.5f,Shoe.Hoof);
                    Leg(60,69,66,5.5f,0x2a2119,0,Shoe.Hoof,true);
                    Cut(Joint.Tail,10,46,-24,34,13, 0,28, 12,40, 10,52, 0,50);
                    Torso(7,0, 66,0, 71,21, 72,70, 56,78, 40,77, 25,74, 11,76, 7,62, 8,38);
                    Cut(Joint.Head,60,50,23,-14,5, 50,1, 100,0, 100,82, 63,79, 58,72, 53,41);
                    break;
                case "hedge_pixie":
                    floating = true;
                    reach = 25;
                    Cut(Joint.Wing,47,56,-17,18,0, 0,25, 20,32, 45,51, 48,66, 14,70, 0,46);
                    Cut(Joint.Claw,60,75,-18,42,19, 53,74, 73,74, 67,100, 50,100);
                    Cut(Joint.Claw,51,76,12,53,-15, 33,72, 55,75, 49,100, 31,100);
                    Cut(Joint.Arm,62,58,48,-46,6, 62,54, 75,61, 76,67, 63,66);
                    Cut(Joint.Weapon,80,62,-41,32,7, 67,68, 86,48, 100,39, 100,59, 73,73, 67,72);
                    Torso(50,49, 63,52, 70,77, 73,84, 37,84, 51,66);
                    Cut(Joint.Claw,51,59,16,26,9, 36,50, 53,54, 49,63, 38,66);
                    Cut(Joint.Head,60,49,-7,11,4, 17,0, 96,0, 94,34, 75,53, 61,55, 38,50, 18,33);
                    break;
                case "ash_imp":
                    stride = 77;
                    reach = 24;
                    Leg(47,60,39,4,0x433941,0,Shoe.Paw,false,1);
                    Leg(57,60,65,4,0x423345,.5f,Shoe.Paw,true,1);
                    Cut(Joint.Tail,57,79,18,-32,11, 56,77, 71,82, 88,69, 100,68, 100,88, 75,87, 56,82);
                    Cut(Joint.Wing,45,35,0,8,2, 0,20, 35,16, 49,36, 31,44, 13,60, 0,53);
                    Cut(Joint.Wing,65,36,0,-12,2, 64,31, 80,20, 85,47, 66,44);
                    Cut(Joint.Claw,64,37,-12,-62,-25, 62,32, 71,37, 86,56, 83,71, 72,69, 61,46);
                    Torso(41,32, 53,20, 65,25, 67,36, 63,49, 69,63, 39,65, 47,48);
                    Cut(Joint.Head,54,25,-20,12,6, 26,0, 79,0, 77,28, 51,27, 38,21);
                    Cut(Joint.Arm,46,34,45,-72,32, 28,42, 42,31, 49,33, 47,40, 34,50, 28,48);
                    Cut(Joint.Elbow,33,46,-6,-99,19, 28,44, 37,45, 36,58, 41,63, 38,73, 23,71);
                    break;
                case "barkshell_beetle":
                    stride = 54;
                    for (int i=0;i<3;i++)
                    {
                        Leg(27+17*i,63,21+28*i,4,0x543b24,i%2*.5f,Shoe.Point,true,-1);
                        Leg(24+15*i,64,5+26*i,4.7f,0x39271f,(i+1)%2*.5f,Shoe.Point,false,-1);
                    }
                    Torso(0,0, 75,0, 73,56, 68,72, 39,79, 10,69);
                    Cut(Joint.Head,69,51,19,-14,4, 64,41, 78,26, 84,47, 80,69, 71,76, 63,71);
                    Cut(Joint.Jaw,78,64,-22,13,5, 70,58, 83,51, 100,36, 100,100, 89,100, 82,90, 81,78);
                    break;
                case "hedge_troll":
                    stride = 42;
                    ArmReach = .13f;
                    reach = 52;
                    Leg(39,77,33,9,0x444021,0,Shoe.Root);
                    Leg(70,75,75,8,0x393821,.5f,Shoe.Root,true);
                    Cut(Joint.Claw,82,41,-14,-44,-14, 76,31, 100,33, 100,85, 88,85);
                    Torso(15,26, 20,10, 78,0, 85,40, 89,65, 81,77, 70,81, 46,80, 29,75, 28,44, 20,37);
                    Cut(Joint.Head,67,29,-13,15,4, 41,0, 100,0, 96,39, 72,38, 54,30);
                    Cut(Joint.Arm,32,30,31,-81,20, 2,41, 18,23, 37,18, 45,28, 31,48, 23,55, 0,52);
                    Cut(Joint.Elbow,16,49,16,-92,18, 0,43, 26,45, 23,60, 26,72, 22,82, 0,80);
                    Cut(Joint.Weapon,21,75,-118,-17,13, 18,72, 29,75, 58,84, 62,90, 59,100, 49,100, 27,86, 19,81);
                    break;
                case "mossling":
                    stride = 34;
                    Leg(25,82,24,4,0x66752c,0,Shoe.Root,true);
                    Leg(46,86,44,5,0x65772b,.5f,Shoe.Root);
                    Leg(73,83,75,4,0x849032,0,Shoe.Root,true);
                    Torso(0,0, 100,0, 100,72, 91,80, 69,90, 45,92, 26,88, 0,75);
                    Cut(Joint.Plume,43,13,-30,29,13, 32,0, 53,0, 50,12, 39,13);
                    Cut(Joint.Eye,69,34,6,-14,3, 49,22, 92,22, 93,43, 51,45);
                    break;
                default: OtherRigs(); break;
            }
        }

        void Beast(float rump, float chest, float belly, float width, int ink)
        {
            stride = (100-belly)*1.95f;
            Leg(rump-3,belly-9,rump-8,width,ink,0,Shoe.Paw,false,-1);
            Leg(rump+5,belly-8,rump+10,width*.89f,ink,.5f,Shoe.Paw,true,-1);
            Leg(chest-4,belly-8,chest,width,ink,.5f,Shoe.Paw);
            Leg(chest+4,belly-8,chest+11,width*.87f,ink,0,Shoe.Paw,true);
        }

        void OtherRigs()
        {
            switch (key)
            {
                case "burrow_rat":
                    Leg(37,76,41,5,0x95614c,0,Shoe.Paw);
                    Leg(51,66,63,5,0x85533d,.5f,Shoe.Paw,true);
                    Cut(Joint.Tail,25,78,24,-14,14, 0,74, 26,74, 27,86, 0,100);
                    Torso(16,0, 64,0, 70,44, 66,61, 60,68, 55,86, 28,89, 15,79);
                    Cut(Joint.Head,57,38,12,-16,3, 61,0, 100,0, 100,67, 81,62, 70,58, 60,45);
                    Cut(Joint.Claw,55,55,26,-67,17, 51,57, 59,49, 70,70, 69,81, 60,80);
                    break;
                case "millstone_crab":
                    for (int i=0;i<4;i++)
                        Leg(20+14*i,51,7+11*i,3,0x65604d,i%2*.5f,Shoe.Point,i%2==0,-1);
                    Cut(Joint.Claw,71,51,38,-56,-11, 68,40, 100,37, 100,100, 72,92);
                    Torso(4,0, 88,0, 83,50, 66,61, 28,62, 16,53);
                    Cut(Joint.Claw,54,49,28,-77,14, 47,44, 64,50, 71,100, 47,100);
                    break;
                case "bog_lurker":
                    Beast(30,58,77,6,0x393821);
                    Torso(0,0, 66,0, 72,38, 68,66, 57,72, 27,71, 13,100, 0,100);
                    Cut(Joint.Head,66,34,-18,11,5, 63,0, 100,0, 100,52, 86,48, 77,46, 71,53, 63,49);
                    Cut(Joint.Jaw,72,47,10,9,3, 67,42, 75,42, 89,48, 100,49, 100,63, 70,61);
                    break;
                case "drift_wolf":
                    Beast(29,62,65,6,0xd9dfe1);
                    Cut(Joint.Tail,21,29,-19,14,12, 0,20, 23,18, 19,54, 18,74, 0,82);
                    Torso(13,0, 68,0, 77,37, 71,65, 52,65, 25,53, 19,37);
                    Cut(Joint.Head,71,33,-22,13,4, 64,0, 100,0, 100,77, 77,70, 67,54);
                    break;
                case "crag_ram":
                case "old_snowmaw":
                    bool ram = key == "crag_ram";
                    Beast(23,61,ram ? 73 : 81,ram ? 5 : 8,ram ? 0x544d42 : 0x968674);
                    Torso(0,0, 69,0, 77,28, 79,57, 73,75, 51,78, 26,74, 0,78);
                    Cut(Joint.Head,71,33,26,-19,6, 56,0, 100,0, 100,62, 76,60, 59,44);
                    break;
                case "ember_salamander":
                    Beast(39,66,76,4,0xd26619);
                    Cut(Joint.Tail,32,63,-29,19,17, 0,51, 35,48, 34,99, 0,100);
                    Torso(23,18, 74,17, 74,53, 65,76, 50,81, 25,68, 23,62);
                    Cut(Joint.Head,70,45,-23,14,5, 62,0, 100,0, 100,65, 75,65, 66,57);
                    break;
                case "vent_tortoise":
                    Beast(25,65,80,7,0x7d6951);
                    Torso(0,0, 83,0, 85,54, 74,79, 35,77, 12,74, 0,73);
                    Cut(Joint.Head,78,59,12,-25,6, 72,47, 100,41, 100,74, 74,75);
                    break;
                case "stormcrest_heron":
                    stride = 84;
                    Leg(28,57,25,2,0x76634e,0,Shoe.Bird,false,-1);
                    Leg(47,54,55,2,0x76634e,.5f,Shoe.Bird,true,-1);
                    Torso(0,23, 45,27, 63,29, 72,32, 75,45, 59,58, 30,64, 0,64);
                    Cut(Joint.Head,63,35,-24,35,4, 32,0, 100,0, 100,30, 75,26, 72,43, 59,39, 55,23, 34,24);
                    Cut(Joint.Wing,47,38,32,-21,5, 0,25, 50,22, 51,39, 37,56, 18,74, 0,73);
                    break;
                case "bogmother":
                case "mire_toad":
                    Beast(20,63,81,8,0x535730);
                    if (key == "mire_toad")
                    {
                        reach = 54;
                        Torso(0,0, 100,0, 100,37, 89,39, 88,52, 72,50, 63,46, 61,50, 78,57, 78,74, 69,82, 36,82, 7,77);
                        Cut(Joint.Tongue,68,51,-8,-13,4, 60,46, 77,51, 89,54, 91,42, 100,41, 100,74, 80,72);
                    }
                    else
                    {
                        Torso(0,0, 100,0, 100,58, 83,73, 69,82, 36,82, 7,77);
                        Cut(Joint.Jaw,67,36,13,-7,4, 52,37, 91,32, 96,48, 81,59, 54,50);
                    }
                    break;
                case "glacier_golem":
                case "thornheart":
                case "sunken_revenant":
                    bool ice = key == "glacier_golem", tree = key == "thornheart";
                    int color = ice ? 0x299ed4 : tree ? 0x392c1c : 0x343238;
                    stride = 64;
                    reach = 40;
                    ArmReach = tree || ice ? .06f : .13f;
                    Leg(41,58,33,9,color,0,ice ? Shoe.Rock : Shoe.Root);
                    Leg(62,59,73,9,color,.5f,ice ? Shoe.Rock : Shoe.Root,true);
                    if (tree)
                    {
                        Cut(Joint.Claw,73,42,14,-53,-22, 68,40, 78,31, 100,98, 79,93, 66,58);
                        Torso(14,0, 92,0, 81,45, 59,59, 37,70, 18,39);
                        Cut(Joint.Head,67,26,-12,14,4, 50,0, 100,0, 89,33, 65,39);
                        Cut(Joint.Arm,43,33,36,-71,21, 21,30, 42,20, 55,30, 30,58, 12,62);
                        Cut(Joint.Elbow,27,54,16,-87,17, 0,39, 33,47, 42,100, 0,100);
                    }
                    else if (ice)
                    {
                        Cut(Joint.Claw,79,33,-16,-41,-21, 76,21, 93,25, 100,78, 82,81, 69,55);
                        Torso(12,0, 90,0, 76,39, 65,66, 39,68, 23,45);
                        Cut(Joint.Head,61,21,-14,16,5, 41,0, 79,0, 73,24, 50,25);
                        Cut(Joint.Arm,29,25,34,-63,20, 9,17, 41,12, 31,53, 5,52);
                        Cut(Joint.Elbow,17,47,23,-88,16, 0,46, 30,44, 41,72, 36,81, 0,84);
                    }
                    else
                    {
                        Cut(Joint.Claw,79,32,-16,-54,-21, 77,22, 97,24, 100,74, 83,70, 75,48);
                        Torso(18,0, 89,0, 80,42, 87,66, 62,73, 32,65, 27,39);
                        Cut(Joint.Head,61,18,-14,16,5, 39,0, 81,0, 75,21, 46,26);
                        Cut(Joint.Arm,32,28,33,-71,21, 12,22, 35,16, 45,25, 28,51, 7,48);
                        Cut(Joint.Elbow,21,42,16,-78,14, 0,43, 29,39, 32,61, 25,82, 0,78);
                        Cut(Joint.Weapon,31,64,-92,-27,13, 30,59, 91,81, 89,86, 24,69);
                    }
                    break;
                case "lucky_impling":
                    stride = 42;
                    Leg(38,78,41,4,0xf5ae14,0,Shoe.Paw);
                    Leg(63,77,69,4,0xf4b514,.5f,Shoe.Paw,true);
                    Cut(Joint.Wing,36,39,12,5,0, 0,9, 36,15, 35,65, 0,60);
                    Torso(24,0, 100,0, 100,78, 67,89, 39,90, 22,73);
                    Cut(Joint.Arm,42,40,19,-37,6, 40,41, 100,31, 100,84, 60,85);
                    break;
                case "mimic":
                    for (int i=0;i<4;i++) Leg(20+i*21,81,18+i*21,4,0x884319,i%2*.5f,Shoe.Rock);
                    reach = 52;
                    Torso(3,57, 33,44, 56,45, 74,54, 89,55, 96,89, 11,91);
                    Cut(Joint.Tongue,51,47,9,-10,5, 43,44, 61,31, 71,32, 83,43, 93,33, 100,33, 100,54, 78,56, 63,45, 49,49);
                    Cut(Joint.Lid,13,52,-23,18,5, 0,0, 100,0, 100,29, 68,33, 42,38, 9,70, 0,63);
                    break;
                case "dusk_wraith":
                    floating = true;
                    reach = 49;
                    Torso(24,0, 75,0, 74,40, 68,54, 81,92, 63,100, 0,100, 0,74, 26,61);
                    Cut(Joint.Arm,34,32,17,-49,9, 0,18, 30,18, 39,28, 22,48, 41,62, 33,70, 0,69);
                    Cut(Joint.Claw,68,38,12,-49,-8, 61,31, 100,48, 100,68, 83,68, 79,52, 67,49);
                    Cut(Joint.Head,57,21,-12,15,4, 28,0, 76,0, 74,21, 37,23);
                    break;
                case "rime_acolyte":
                    floating = true;
                    reach = 35;
                    Torso(0,0, 71,0, 65,33, 70,83, 82,100, 0,100);
                    Cut(Joint.Arm,64,33,-33,34,4, 59,31, 74,27, 86,9, 100,10, 100,41, 82,59, 64,49);
                    Cut(Joint.Head,50,21,-11,12,3, 25,0, 68,0, 63,23, 45,26);
                    break;
                case "frostbinder":
                    floating = true;
                    reach = 44;
                    Torso(0,0, 63,0, 66,43, 72,100, 0,100);
                    Cut(Joint.Arm,62,39,-22,26,4, 58,32, 79,34, 81,0, 100,0, 100,33, 74,96, 70,90, 77,46, 68,66);
                    Cut(Joint.Head,56,22,-14,17,4, 30,0, 72,0, 65,22, 41,21);
                    break;
                case "dew_slug":
                    floating = true;
                    reach = 39;
                    Torso(0,53, 70,59, 81,51, 94,51, 91,100, 0,100);
                    Cut(Joint.Head,87,56,-17,30,8, 75,0, 100,0, 98,58, 78,63);
                    break;
                case "volt_eel":
                    floating = true;
                    reach = 43;
                    Torso(0,60, 38,54, 44,39, 64,38, 97,100, 0,100);
                    Cut(Joint.Head,53,43,-17,21,8, 0,0, 100,0, 100,36, 67,38, 45,51, 0,46);
                    break;
                case "stormcoil":
                    floating = true;
                    reach = 42;
                    Torso(0,44, 29,32, 40,30, 73,30, 100,49, 100,100, 0,100);
                    Cut(Joint.Head,32,36,-21,26,9, 0,0, 100,0, 100,29, 43,28, 46,40, 11,42);
                    break;
                case "gust_sprite":
                    floating = true;
                    reach = 29;
                    Cut(Joint.Tail,40,48,-12,23,8, 0,29, 39,27, 50,61, 39,91, 0,100);
                    Torso(14,0, 100,0, 100,100, 43,100, 40,67, 24,51);
                    Cut(Joint.Head,61,45,-11,14,3, 35,10, 89,18, 89,54, 76,71, 58,62);
                    break;
                case "spark_wisp":
                    floating = true;
                    Cut(Joint.Flame,45,56,25,-35,7, 0,48, 100,47, 100,100, 0,100);
                    Torso(0,0, 100,0, 100,51, 80,66, 44,63, 0,55);
                    break;
                default:
                    if (!CutRig() && !ClimbRig()) Torso(0,0, 100,0, 100,100, 0,100);
                    break;
            }
        }
    }
}
