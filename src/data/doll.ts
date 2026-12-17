import type { ArmorSlot, WeaponKind } from './types';

/**
 * The paper hero (2026-11-29, his pick: a jointed paper doll with brass pins): stiff paper pieces that turn about their
 * pins, each wearing its own gear. One drawing per piece and kit is game art `doll_<kit>_<piece>` (src/assets/art); the
 * pins below are in that drawing's own px (y down), cut from one 896 x 1200 sheet per kit.
 *
 * - `parent` / `at`: the piece it hangs from and where on that parent's drawing its pin sits.
 * - `tip`: the end of the piece's axis (from the pin), the direction a bone of the moves points it.
 * - `order`: drawing order, low first (the far arm behind everything, the skirt over the thighs, the near arm and sword
 *   in front).
 * - `slot`: the gear slot whose kit it wears (helm = head; body = chest, upper arms and skirt; legs = hips and thighs, the
 *   pants; gloves = forearms and hands; boots = shins and feet; weapon = the sword). A worn armor piece names its kit
 *   (`ArmorDef.kit`, default 'a'); an empty slot wears kit 'a'. Body armor leaves the legs alone (his notes 19 and 23,
 *   2026-12-06).
 * - `over`: a worn piece in this slot dresses it instead (none uses it since step 7 of the playtest run).
 * - `top` / `cut`: the top `cut` of the drawing (a share of its height, from its top) wears this slot's kit, the rest
 *   `slot`'s: each shin drawing is the knee of the pants over a boot shaft, so leggings dress the knee down to where a
 *   boot starts and boots the shaft (the hem of kits a, c and e ends at 0.46 of the shin's height).
 * - `held`: the equipped weapon's own art in the near (right) fist in place of the kit's sword, per weapon kind.
 * - `sway`: a worn extra (the robe's skirt): it has no moves of its own (it is not in the baked moves file) and turns
 *   with its parent plus `share` x the mean turn of the `with` pieces away from how they sit on the parent (so it hangs
 *   as drawn in the rest pose and swings `share` as far as they do). Its drawing is optional: a kit without one draws
 *   nothing there (no kit a stand-in).
 *
 * The moves (idle, attack, cast, hit, die, run) are baked on the designer's PC from Unity's sample mannequin into
 * unity/Assets/Resources/DollMotion/ (git-ignored, unity/Assets/Editor/DollTest.cs `Bake`); without them the game
 * draws today's hero.
 */
export interface DollPieceDef {
  name: string;
  parent: string | null;
  slot: 'helm' | 'body' | 'legs' | 'gloves' | 'boots' | 'weapon';
  over?: ArmorSlot;
  top?: ArmorSlot;
  cut?: number;
  size: [number, number];
  pin: [number, number];
  tip: [number, number];
  at?: [number, number];
  order: number;
  sway?: DollSway;
}

/** A worn extra's swing (DollPieceDef.sway): the pieces it follows and how much of their mean turn it takes. */
export interface DollSway {
  with: string[];
  share: number;
}

/**
 * How a kind of weapon sits in the near fist in place of the kit's sword: its upright art (`WeaponDef.art`) hangs on the
 * sword's pin by its grip point (`grip`, the art's middle across), along the sword's axis, its length `size` x the
 * hero's height as on today's hero. Measured on stills at 3x (week plan job 4).
 */
export interface DollHeld {
  /** Extra turn in degrees, + = counterclockwise as he faces right (the tip toward his back when it points up). */
  turn: number;
  /** Times the item's own `size` (default 1). */
  size?: number;
  /**
   * The class page's stance tries only (`DollStance`, try A then try B): this kind's grip turn in the fist instead of
   * the stance's own `grip` (the wand on a mage stance made for the staff); a third value for the matched stance. Unused
   * unless the tries are on.
   */
  tries?: number[];
}

/**
 * A standing stance for the class page, as a try (job 7 of his 2026-12-07 playtest; nothing in the game uses it unless
 * CreateScreen.StanceTry is 1, 2 or 4). Built on the baked idle's first frame: the legs keep idle's angles, scaled by
 * `stride` away from straight down, and come back to idle's ground line; the pieces in `dirs` are set to a direction of
 * their own. The weapon sits square across the near fist (as in every baked move), turned by `grip`.
 */
export interface DollStance {
  /** What the stance is, in a few words (from the references). */
  idea: string;
  /** The legs' share of idle's spread (1 = idle's, below 1 narrower, above 1 wider). */
  stride?: number;
  /** Pieces set apart from idle: their axis (pin to tip) as a direction in degrees, 0 forward as he faces right, 90 up. */
  dirs: Record<string, number>;
  /** The weapon's turn from square across the near fist, degrees, + counterclockwise (default 0). */
  grip?: number;
  /** A second weapon of the same kind square across the far fist turned by this much (the rogue's second dagger); unset: none. */
  offGrip?: number;
}

export interface DollDef {
  /** The kits drawn so far: `a` the look he picked, `b` steel plate, `c` leather (hood, jerkin, bracers, soft boots), `d` cloth robe
   *  (hood, robe, wraps, slippers), `e` bark and bramble (Thornwarden: helm, bracers, gloves, leggings, boots), `f` a cream
   *  linen shirt (Traveler's Garb: chest and sleeves), `g` a blue steel helm with a copper crest (Stormwatch). A kit may draw
   *  only some pieces: the rest come from kit a. */
  kits: string[];
  pieces: DollPieceDef[];
  held: Record<WeaponKind, DollHeld>;
  /** The class page's stance tries per class id: try A, try B, then the stance matched to the drawn figure (StanceTry 4,
   *  with the cream shirt) (DollStance). */
  stances: Record<string, DollStance[]>;
}

export const DOLL: DollDef = {
  kits: ['a', 'b', 'c', 'd', 'e', 'f', 'g'],
  held: {
    bow: { turn: 90 },
    sword: { turn: 0 },
    axe: { turn: 0 },
    hammer: { turn: 0 },
    dagger: { turn: 0 },
    // Darts: the dagger's hold until its own is drawn (three darts fanned between the fingers, BOOKS_SPEC section 4).
    darts: { turn: 0 },
    // Maul and Orb: the axe's and the staff's holds for now (an effects session makes holds follow the weapon).
    maul: { turn: 0 },
    staff: { turn: 0 },
    orb: { turn: 0 },
    wand: { turn: 0, tries: [-75, -5] },
  },
  // Tries only (job 7): his right arm is the near one, its pieces `arm_near_*` / `hand_near`; the far arm is his left.
  stances: {
    warrior: [
      { idea: 'plough: hilt by the right hip, point up and forward at the face', stride: 1.1, grip: -20,
        dirs: { arm_near_upper: -100, arm_near_lower: -10, hand_near: -40, arm_far_upper: -80, arm_far_lower: -20, hand_far: -30 } },
      { idea: 'high guard: the right arm raised forward, blade near upright in front of him', stride: 1.25, grip: -20,
        dirs: { arm_near_upper: -60, arm_near_lower: 30, hand_near: 0, arm_far_upper: -100, arm_far_lower: -60, hand_far: -70 } },
      { idea: 'as drawn: the right fist low at the hip, the blade up and forward across him, the left fist hanging in front', stride: 1.1, grip: 10,
        dirs: { arm_near_upper: -110, arm_near_lower: -45, hand_near: -55, arm_far_upper: -75, arm_far_lower: -25, hand_far: -40 } },
    ],
    mage: [
      { idea: 'staff stood near upright in the right fist, top leaning forward, the left fist raised to cast', stride: 0.8, grip: -40,
        dirs: { arm_near_upper: -95, arm_near_lower: 25, hand_near: 25, arm_far_upper: -30, arm_far_lower: 60, hand_far: 70 } },
      { idea: 'staff guard: both hands on it, low across the body, the head forward and up', stride: 1.2, grip: -20,
        dirs: { arm_near_upper: -95, arm_near_lower: -20, hand_near: -45, arm_far_upper: -73, arm_far_lower: 20, hand_far: -5 } },
      { idea: 'as drawn: the staff in the right fist by the hip, its foot on the ground behind, its head by the chin; the left fist up to cast', stride: 1.1, grip: 15,
        dirs: { arm_near_upper: -120, arm_near_lower: -45, hand_near: -50, arm_far_upper: -70, arm_far_lower: 35, hand_far: 45 } },
    ],
    rogue: [
      { idea: 'knife guard: lead dagger high in front, the right one low by the hip, both points forward', stride: 1.15, grip: -10, offGrip: -30,
        dirs: { arm_near_upper: -105, arm_near_lower: -15, hand_near: -50, arm_far_upper: -40, arm_far_lower: 20, hand_far: -20 } },
      { idea: 'low crouch: the right dagger up by the chest, the lead one low and forward', stride: 1.4, grip: -40, offGrip: -20,
        dirs: { arm_near_upper: -80, arm_near_lower: 40, hand_near: 10, arm_far_upper: -75, arm_far_lower: -20, hand_far: -40 } },
      { idea: 'as drawn: the right dagger low by the hip pointing down and back, the left fist forward with its dagger up', stride: 1.1, grip: -157, offGrip: -31,
        dirs: { arm_near_upper: -110, arm_near_lower: -45, hand_near: -60, arm_far_upper: -85, arm_far_lower: 15, hand_far: 5 } },
    ],
  },
  pieces: [
    { name: 'hips', parent: null, slot: 'legs', size: [162, 127], pin: [80.54, 62.91], tip: [80.29, 31.42], order: 9 },
    { name: 'chest', parent: 'hips', slot: 'body', size: [191, 256], pin: [113.55, 241.62], tip: [110.8, 36.37], at: [80.29, 31.42], order: 8 },
    { name: 'head', parent: 'chest', slot: 'helm', size: [276, 258], pin: [169.86, 231.99], tip: [169.86, 13.6], at: [110.8, 36.37], order: 7 },
    { name: 'arm_near_upper', parent: 'chest', slot: 'body', size: [144, 236], pin: [77.31, 54.9], tip: [53.52, 191.08], at: [25.4, 47.58], order: 17 },
    { name: 'arm_near_lower', parent: 'arm_near_upper', slot: 'gloves', size: [83, 183], pin: [41.86, 40.07], tip: [41.66, 156.32], at: [53.52, 191.08], order: 16 },
    { name: 'hand_near', parent: 'arm_near_lower', slot: 'gloves', size: [96, 134], pin: [38.14, 23.44], tip: [45, 125.08], at: [41.66, 156.32], order: 15 },
    { name: 'sword', parent: 'hand_near', slot: 'weapon', size: [147, 640], pin: [71, 498], tip: [73, 4], at: [42.39, 86.46], order: 14 },
    { name: 'arm_far_upper', parent: 'chest', slot: 'body', size: [144, 236], pin: [65.28, 54.81], tip: [89.34, 190.8], at: [176.87, 67.3], order: 3 },
    { name: 'arm_far_lower', parent: 'arm_far_upper', slot: 'gloves', size: [83, 182], pin: [39.38, 39.28], tip: [39.72, 155.53], at: [89.34, 190.8], order: 2 },
    { name: 'hand_far', parent: 'arm_far_lower', slot: 'gloves', size: [96, 134], pin: [56.44, 23.53], tip: [48.52, 125.08], at: [39.72, 155.53], order: 1 },
    { name: 'leg_near_upper', parent: 'hips', slot: 'legs', size: [135, 286], pin: [68.11, 52.13], tip: [65, 243.34], at: [37.58, 89.53], order: 12 },
    { name: 'leg_near_lower', parent: 'leg_near_upper', slot: 'boots', top: 'legs', cut: 0.49, size: [122, 281], pin: [57.3, 49.56], tip: [59.98, 250.14], at: [65, 243.34], order: 11 },
    { name: 'foot_near', parent: 'leg_near_lower', slot: 'boots', size: [161, 115], pin: [42.11, 27.71], tip: [149.95, 93.22], at: [59.98, 250.14], order: 10 },
    { name: 'leg_far_upper', parent: 'hips', slot: 'legs', size: [135, 286], pin: [68.11, 52.13], tip: [65, 243.34], at: [105.62, 78.71], order: 6 },
    { name: 'leg_far_lower', parent: 'leg_far_upper', slot: 'boots', top: 'legs', cut: 0.49, size: [122, 281], pin: [57.3, 49.56], tip: [59.98, 250.14], at: [65, 243.34], order: 5 },
    { name: 'foot_far', parent: 'leg_far_lower', slot: 'boots', size: [161, 115], pin: [42.11, 27.71], tip: [149.95, 93.22], at: [59.98, 250.14], order: 4 },
    // worn extras (no moves of their own), after the baked pieces
    { name: 'skirt', parent: 'hips', slot: 'body', size: [240, 300], pin: [120, 22], tip: [120, 290], at: [80.3, 45], order: 13, sway: { with: ['leg_near_upper', 'leg_far_upper'], share: 0.5 } },
  ],
};
