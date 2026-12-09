# OutpostZero Unity port

This Unity 6 project runs the game in C# on Windows and in a WebAssembly player. The HTML game remains in the root of the checkout. The baseline for this port is fork commit `b76e7ca90f74e4642b3ef98bb8ae14ece46159cf`.

## Play locally

- Windows. Run `Builds/Windows/OutpostZero.exe` and keep its sibling files in place.
- Browser. From the repository root, run `python -m http.server 8000` and open [the local Pages build](http://localhost:8000/docs/). The [original browser game](http://localhost:8000/) is available from the same server.
- Unity. Open this folder in Unity `6000.6.12f1` with Windows Build Support (Mono) and Web Build Support. Open `Assets/OutpostZero.unity` before entering Play mode. The **Outpost Zero** menu builds each player into `Builds`.

## GitHub Pages

The branch contains a static Unity Web build in the repository's `docs/` folder, with relative asset paths and a `.nojekyll` file. Unity's build compression is disabled so the host can serve the standard JavaScript, WebAssembly and data files without custom compression headers.

After the branch is approved and pushed, set the fork's **Settings → Pages** source to **Deploy from a branch**, choose `unity-port` and `/docs`, and save. GitHub should report the deployed URL as `https://colahkiin.github.io/OutpostZero/`. Use the URL shown in Pages to verify the deployment. [GitHub Pages publishing sources](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site)

To refresh the site, run **Outpost Zero → Build Web** and then run `node UnityPort/Tools/stage-pages.mjs` from the repository root. From the repository root, run `node UnityPort/Tools/browser-smoke.mjs --pages` to serve and exercise the packaged files at `/OutpostZero/` in a fresh Edge profile. Set `OUTPOST_EDGE` to override the Edge path.

## Saves

The Unity game autosaves locally and can export or import its own save code through the menu. Windows and Web have separate local saves. Transfer between players by exporting and importing the code.

To bring progress over from the original, export its version 2 JSON and run the following from the repository root.

```powershell
node UnityPort/Tools/migrate-save.mjs browser-save.json unity-save.json
```

Paste the output into the Unity import field. The converter writes a new file and preserves the original export. It brings over the seed, position, party, character levels and passives, equipped material tiers, resource stacks, supported buildings, waypoints and resource depletion. Equipment options, unequipped gear, free storage, existing debris and additional portals are omitted. Converted cooldowns have seconds remaining and station production starts with a new partial-minute accumulator.

## Parity status

The port has four character kits, the original resource and recipe tables, six regional tiers, movement and automated attacks, loot, progression, crafting, base structures and turrets, shared material storage, travel, difficulty settings and local saves. Original artwork is extracted from the HTML into Unity texture assets. Run `node UnityPort/Tools/extract-original.mjs` from any working directory to regenerate that catalog and art with Node.js and FFmpeg.

Full parity remains open. The Unity UI omits parts of the original equipment, option-roll, free-storage and management interfaces. Some skill timing, enemy migration, collision, debris, portal behavior and visual effects differ. Touch controls require device testing and the initial Unity visual layout needs broader browser and display-size coverage.


## Verification

The Windows player has a batch smoke test. Run `Builds/Windows/OutpostZero.exe -batchmode -nographics -outpost-smoke -logFile smoke.log` and check for the success line. It compares the opening state and one fixed-seed chunk with the original browser game, then checks harvesting, bandage crafting and healing, native save round-trip and sprite sheet dimensions. The Edge smoke script captures the HTML baseline, Unity gameplay and Unity crafting menu in `Builds/Verification`. Pass `--effects` to activate the katana skills and capture the attack and buff effects.
