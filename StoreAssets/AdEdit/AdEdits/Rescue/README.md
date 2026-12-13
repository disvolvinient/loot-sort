# Loot Sort ad candidates and revisions

Use StoreAssets as the MakeMyClip workspace. All the current timelines use 1440 × 1800, 30 fps. The MP4s in the workspace root are delivery copies. Keep the section media, timelines and session.json together for editing.

| MakeMyClip ID | Source sections | Revision |
| --- | --- | --- |
| 001-lootsort | AdEdits/Distinct/2 | The meter sections use the original HUD and sale amounts. The end card is unchanged. |
| 004-lootsort | AdEdits/Distinct/5 | Six hesitate sections replace the hint sections. The question, FAIL and gallery are unchanged. |
| 005-rescue | AdEdits/Rescue/5 | Eight sections of a Unity animation and three editable captions. |
| 006-asmr | AdEdits/Rescue/6 | Seven sections, no caption track, no added pointer, no background music. |
| 007-rent | AdEdits/Rescue/7 | Nine sections with five editable captions. The final sale takes earnings from 2755G to 3205G. |

The video track holds independent shots with synchronized sound. Edit the headline captions on the titles track where present. Motion graphics, in-scene text, sounds, meters and character animation are part of the individual shots. To change these elements, edit and regenerate the relevant media.

## Source scripts

Run from the Unity project root. Back up custom edits to section media before regenerating.

- For 001 or 004, run `python StoreAssets/AdEdits/Distinct/variants.py 1` or replace 1 with 4. The script reads the original cuts or the Unity panic recording. The Play Now clips for 001–003 have their own generator in Distinct/endcards.py.
- Rescue.cs is a Unity CLI script for Play Mode in the LootSort scene, outside the Assets folder. Select the 1440 × 2560 portrait Game view and keep it rendering. Run Unity CLI command script eval --file StoreAssets/AdEdits/Rescue/Rescue.cs. It creates the animated shop in memory. Wait for the new Final finished entry in Temp/RescueFrames/takes.log before leaving Play Mode. The production script trims the 380-pixel overscan above and below each frame.
- Run `python StoreAssets/AdEdits/Rescue/produce.py 5` to rebuild the eight rescue sections from the temporary Unity frames. The already-rendered sections work without the temporary frames.
- Run the same command with 6 or 7 for the sorting and rent sections. Those use the recorded clips directly. The score function mixes game audio with timed effects. The sequence function controls source frames, timing, payout and zoom cues.

The render scripts use Python, OpenCV, SciPy, NumPy, Pillow, Arial Black, FFmpeg with h264_nvenc and the shared helpers in the parent AdEdits folders. Adjust trims and caption positions if changing section lengths.
## Latest 006 and 007 timelines

Use foley.py from this folder to rebuild the foley-* sections for 006. It creates all sounds locally and replaces the complete audio including the logo cue. See LootSort-Assets.txt for the original CC0 effect renders. Use rent_days.py to regenerate the days-* sections for 007. The invoice, title card and caption track stay in place. The updated MakeMyClip timelines are 006-asmr and 007-rent. In each numbered folder, before-audio-days.mp4 is the earlier master and mix-v2.mp4 is the updated MakeMyClip render. The delivered files remux the original 006 picture or 007 sound with the revised stream to prevent re-encoding the unchanged stream.
