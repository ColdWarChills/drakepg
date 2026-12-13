"""Queue original paper effect keys through this project's Qwen graph. Dry run by default."""
import argparse
import qwen_batch as q

SUBJECTS = {
    "hit": (
        "One impact burst, frozen just after contact. Eleven asymmetric red and gold "
        "folded paper diamonds fan outward from a tiny ivory four-point spark. "
        "Make the longest kite point up and to the right. Leave broad open gaps between "
        "the rays. A few dark red torn paper triangles follow the large pieces."
    ),
    "slash": (
        "A single clockwise cut made from a tapered ribbon of folded golden paper. "
        "The crescent bows to the right, with a needle-thin tail at eleven o'clock "
        "and a broad torn leading tip near four o'clock. One white cut edge, one "
        "burnt orange underside, three tiny triangular chips peeling behind the tip. "
        "The centre of the arc is empty."
    ),
}
STYLE = (
    "One isolated effect for a hand-cut storybook battle. Orthographic front view. "
    "Crisp flat shapes, ivory cut edges, hard folds with one distinct shadow plane, "
    "subtle fibre grain. Keep the whole silhouette inside the central 80 percent "
    "of a square. Single frame. No character, scenery, lettering, weapon, sparks "
    "made of light, glow, frame, cast shadow, checkerboard or contact sheet. "
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("effect", choices=SUBJECTS)
    parser.add_argument("--matte", action="store_true", help="magenta for video instead of an alpha request")
    parser.add_argument("--seed", type=int, default=1703)
    parser.add_argument("--run", action="store_true", help="submit one image on the local ComfyUI server")
    args = parser.parse_args()
    background = ("Fill all empty space with uniform bright magenta RGB 255 0 255. "
                  "Keep all magenta and purple out of the design." if args.matte else q.RGBA_CLOSE)
    prompt = STYLE + SUBJECTS[args.effect] + " " + background
    suffix = "matte" if args.matte else "cutout"
    target = q.REVIEW / "paper_vfx" / f"{args.effect}_{suffix}_{args.seed}.png"
    print(prompt, target, sep="\n")
    if not args.run:
        print("Preview only. Add --run to queue one generation.")
        return
    if target.exists():
        parser.error("That key already exists. Choose a different --seed.")
    client = q.Comfy("http://127.0.0.1:8188")
    client.check()
    target.parent.mkdir(exist_ok=True, parents=True)
    data = client.generate(prompt, [], (1024, 1024), args.seed, 30)
    with target.open("xb") as file:
        file.write(data)
    print("Saved", target)


if __name__ == "__main__":
    main()
