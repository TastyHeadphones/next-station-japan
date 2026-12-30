# Postcards from Ōtemachi

![The print includes the bilingual station name, line colour, time and a red train stamp](Postcard.jpg)

**Press C or click the left stick** on the platform, in a passage or on board. The camera saves the centre of the view, including the focus, film and grain you chose. Hold Z, the right mouse button or LT for a close look. You can take a picture while reading a guide or travelling with friends. The game pauses solo travel while you browse the album. A group train keeps moving.

**Open Pause → Postcards** or press Esc and then C. The newest print comes first. Flip through the album with the arrow keys, bumpers or the two on-screen arrows. The arrows wrap around. Choose **Open folder** to find the originals. Back returns you to Pause.

![A Japanese commuter car on a postcard, with the selected album page and browse controls](Album.png)

## Two riders in one frame

In a private Tokyo ride, [sit beside your companion](Companions.md#sit-together). Close the guide and release zoom. The camera icon shows **Tab / Y** in first person. Press that button to frame the pair from the aisle. Make small adjustments with the mouse or right stick. Either passenger can wave with **G** or the left bumper.

When the icon changes to **C / L3**, press **C** or click the left stick to save your own picture. Your friend can take a different one. Press **Tab** or **Y** to return to first person. Press **E** or **A** to stand.

![Two passengers aboard the local at Suidōbashi. A green seal shows two heads in a coach window beside the red station mark.](BenchPortrait.png)

The [green seal](../Assets/Scripts/Tokyo/StationStamps.cs) marks the shared bench view or an eligible arrival photo. It has no passenger names or chat. The print can show both avatars and the location. It stays on your device until you choose to share it. The red postmark identifies the place where the photo was taken. Neither seal earns the transfer stamp at the destination.

## Arrival photo

| Looking back from the platform | Facing the other passenger |
| --- | --- |
| ![Aki photographs Ren leaving the train](Portraits/arrival-host.jpg) | ![Ren photographs Aki at Kanda](Portraits/arrival-guest.jpg) |

Both views come from the same local journey in 0.9.6. The red seal shows the station. The green seal indicates that the camera framed a companion. The journal count stays at one.

In a shared Tokyo ride, [finish the same ticket together](Companions.md#wait-at-the-destination-in-096). Once both of you are on the destination platform, face your companion. Leave a few steps between you and keep their head and chest near the centre. Choose a clear sightline past pillars and other passengers. Watch for **Arrival photo** and the camera icon. Press **C** or click the **left stick** to take the print. Your friend can wave with **G** or the left bumper.

You have up to **45 seconds** from the moment your game sees your companion get off the final train. You can take the picture in first person. Only your friend needs to be in the frame. The [camera](../Assets/Scripts/PostcardCamera.cs) checks the framing and pairing again just before capturing the picture. Turning away or stopping sharing can leave you with the ordinary red postmark alone. The green seal checks framing, so it can still appear if someone steps between you.

No picture is automatic or sent to the other passenger. Each person can save a local copy. If the cue never appears, check that the map is closed, you are both still on that platform and the companion signal is fresh. A missed exit update can prevent the seal. You can still use the ordinary shutter.

## What gets printed

The view is a centred 16:9 crop inside a 1920 × 1280 PNG. A lower-resolution display gives less detail in the print. A wider display loses a little on each side. The colour bar identifies the line. The station name switches to a pair of names while the train is moving. The time is the game's clock at the shutter. It can repeat when you start a new journey. The stamp is original game art, independent of your travel journal. Taking a photo never grants a ticket stamp.

| Trip | A shot to try |
| --- | --- |
| Marunouchi Line, Ōtemachi | Frame the station name on the left and the red train on the right. |
| On the train toward Tokyo | Turn toward the seats. Move the focus past the handgrips to the paper. |
| Akasaka-mitsuke, full game | Stand on the upper island to fit two different train colours into the same picture. |
| Shiosai | Look for the seaside seal and the names of the actual stops on a rapid or express. |

## Storage and privacy

- Pictures are local. Each passenger profile has an album under `Postcards` in the game’s persistent data directory. The local preference stores a random directory name. Back up the files before resetting preferences. The game never uploads them to a gallery or a Cloud save.
- Prints omit the game interface, chat, name tags and companion markers. Visible 3D passengers, signs, route maps and the contents of the scene can appear. Ask other people before sharing a group picture. The folder is accessible to the local OS account. This is not private storage on a shared computer.
- A print can take a few megabytes. Allow the current exposure to finish before taking another or quitting. Move or delete files in the operating system, then reopen the album. The game ignores other filenames and unfinished writes. A missing or damaged print can be skipped. If a save fails, check free space and folder permissions.

## Verification

For the arrival check, have two people alternate who gets off first. Compare each rider’s print while facing the other with one facing away. The second should keep only the normal postmark. Repeat after 45 seconds, after stopping sharing and with a later train. Check a narrow and a wide display because the printed crop changes. Verify both journal stamps independently, including a run without taking any pictures.

The [Mac probe](../Tools/PostcardProbe.cs) exercises the print path in a separate player with Steam and sound disabled. From the repository run the command below with an unused destination.

```sh
python3 -B Tools/check_mac_window.py --postcards /tmp/nsj-postcards
```

The 0.5.8 checks took four pictures with the interface visible, requested each shutter twice in the same frame, reopened all prints after restart and compared the saved bytes. The red, yellow and teal line colours matched the displayed pixels. The test moved the train and world clock ahead together by 12 seconds between the first two pictures. The stamps changed from 11:00 to 11:02 during one visit. A separate trial on the Chūō–Sōbu Local showed 御茶ノ水 → 秋葉原. Check the controls, folder opening, disk errors and an actual shared ride by hand on each target platform. The automated probe calls the shutter directly.

The [Edit Mode suite](../Assets/Tests/EditMode/PostcardTests.cs) checks place names, direction of travel, both readback orientations, PNG dimensions, two profiles, invalid files, colliding times and failed writes. The [art inventory](../ASSETS.md) describes how to rebuild the lettering.

See the silent 24-second `Builds/PostcardTest/Postcards.mp4` and `Builds/PostcardTest/Review.html` locally. These scripted shots came from a native Mac player. Cuts skip the print wait, menu navigation and journeys between locations. The three pictures in the edit are separate from the four test files.
