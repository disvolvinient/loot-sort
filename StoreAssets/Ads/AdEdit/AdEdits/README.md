# Loot Sort • four separate ad cuts

Open StoreAssets as the MakeMyClip workspace and select one of the following timelines. The outputs use 1440 × 1800 at 30 fps, with stereo game audio and a −14 LUFS mix target.

| Timeline | Edit | Section media | Regeneration argument |
| --- | --- | --- | --- |
| 001-lootsort | Wrong shelf, rewind, sales, reward | Distinct/2 | 1 |
| 002-lootsort | Two countdown rounds and the last move | Distinct/3 | 2 |
| 003-lootsort | Starter shop, milestones and a matched Lv1/Lv15 wipe | Distinct/4 | 3 |
| 004-lootsort | Six missed matches, failure and gallery | Distinct/5 | 4 |

The v0 track holds independent media sections. Trim or rearrange them directly in MakeMyClip. The titles track holds each ad's editable headline. The section audio, animated graphics, reaction labels and motion are rendered together. Each section folder includes a segments.json file with the original frame boundaries for this version. Keep session.json, timelines, AdEdits and the original clip files together. The original cuts are in the MakeMyClip edit history.

## Changing the motion

Distinct/edit.py defines the four cuts and uses shared drawing helpers from motion.py. Distinct/Takes contains the five extra Unity recordings. The sound sources live in Assets/LootSort/Audio. The additional drum hits are generated in edit.py.

Run `python StoreAssets/AdEdits/Distinct/edit.py 4 --proof` from the Unity project root to check the fourth ad's visual effects in Temp/style4.png. The proof excludes the editable MakeMyClip text track. Omit `--proof` to replace the section media for ad 4. Use the regeneration argument in the table for the other ads. Rendering requires Python, NumPy, Pillow, OpenCV, Arial Black and FFmpeg with h264_nvenc. The parent motion.py is the previous edit and should only be imported for shared functions.

Back up any manual media changes before regenerating. If a segment length changes, adjust its trims, later cuts and caption positions in MakeMyClip. Use timeline_export with the chosen timeline ID to render the finished composition.