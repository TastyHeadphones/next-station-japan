# Bring stamps from the demo

**In the full game, open Travel journal from the title screen. Choose Copy demo stamps or press I.** This option appears when the offline demo on this computer has marks your current profile lacks. Close the demo first. Use the same computer login for both games.

![Six additions offered to the offline profile, including a paper ticket and two seaside stamps](DemoStamps.png)

## Choose what to keep

1. On **Select stamps to copy**, check the recipient above the list. Everyone using this computer login shares the demo and a separate full-game **Offline guest · This computer only** journal. The guest journal never syncs, even if you later sign in to Steam. If the recipient is a Steam account, check the displayed name. Copy only your own stamps.
2. The green checks start on. Click a mark to exclude it or click again to restore it. With a controller, move the menu pointer and press **A**. A dash means that row adds nothing.
3. Check the number on **Copy stamps**. Use **Cancel** or **Esc** to leave everything as it was. Choose **Copy stamps** or press **Enter/Return** to add the selection. With every mark unchecked, **Select at least one stamp** replaces the action.
4. Check the journal. Reopen **Copy demo stamps** for any marks you skipped. Once you have them all, the option disappears until you earn another eligible stamp in the demo.

![Only the paper souvenir and Shiosai station 03 selected, leaving the service count at two](DemoSelected.png)

## Reading the numbers

The first row counts **Tokyo rail services**. The three stops on the fictional Shiosai Line have their own row. The full journal in this example already has Chiyoda and the Chūō-Sōbu Local. The demo has Chiyoda and Marunouchi. Only **M** appears here because both journals already have Chiyoda. The arrow shows what your selection will do to the service count. The yellow local and orange rapid at [Ochanomizu](Ochanomizu.md#preview-ticket-11-in-the-demo) count separately even where they share stops.

| Row | Missing from this profile | First copy | Next copy |
| --- | --- | ---: | ---: |
| Tokyo rail services | M · Marunouchi | 0 | 1 |
| Transfer tickets | 02 · Tokyo to Hibiya | 0 | 1 |
| Ōtemachi on foot | Four-platform walk | 0 | 1 |
| Souvenir ticket | Stamped paper ticket to Tokyo | 1 | 0 |
| Shiosai Line | Station numbers 01 and 03 | 1 | 1 |
| **Items added** | | **2** | **4** |

The first copy keeps the counter at 2/29. The second raises it to 3/29. Both steps together add six marks. The [demo journal](../Assets/Scripts/Tokyo/DemoStampPlan.cs) stays intact. The full game's journey count stays at four in this example, even though the demo recorded fifteen journeys.

![Marunouchi and Chiyoda both stamped after the second selection, with the new paper ticket and completed walking tour](DemoCopied.png)

## What stays separate

The full game accepts at most 17 marks from the local demo. These are four services, eight transfer tickets, the interchange walk, the souvenir ticket and three Shiosai station stamps. The player chooses which ones to add. Completed-journey totals, current trips, player names, appearance, settings, postcards, block lists and chat preferences remain separate. There is no continuous link between the journals and no undo command for stamps already added.

If you confirm a copy to a Steam account, the selected stamps may sync through [Steam Cloud](Cloud.md#copying-local-demo-stamps). Signing in alone never imports guest stamps. The demo does not identify who earned a local stamp. Use separate computer logins for separate guest journals.

## If the review closes

If a late Cloud update adds a mark while you are choosing, the selection may no longer describe what is missing. The game closes that review instead of applying your checks to a changed list. If **Couldn’t save** appears, return to the title, reopen **Travel journal** and check the recipient and missing marks again. An item that already arrived through Cloud will be absent from the new offer.

If the Steam account changes or the game can no longer verify it, use **Quit**. Confirm the intended account in Steam and start the game from its library. A restart is required even if you switch back. Review the stamps again before copying.

## Reproduce the Mac check

On an Apple silicon Mac with the [project editor](../ProjectSettings/ProjectVersion.txt), choose a new destination and run the following command from the checkout.

```sh
python3 -B Tools/check_demo_import.py --captures /tmp/nsj-demo-stamps-080
```

The [runner](../Tools/check_demo_import.py) gives the two editions a shared temporary application identity. It checks the identity, disables audio and launches offline. The [probe](../Tools/DemoImportProbe.cs) creates synthetic saves inside this temporary profile. It runs five processes in order.

| Launch | Evidence |
| --- | --- |
| Demo | Writes two service marks, a transfer, the walk, paper souvenir and two seaside stamps. |
| Full game | Creates prior progress, preserves a future-format slot and cancels the copy at 1440 × 1080. |
| Full game | Checks that cancellation persisted. Opens all ten translations at 1920 × 1080. Tries an empty selection, then copies two marks followed by the remaining four. |
| Full game | Restores all additions and checks for a duplicate offer. |
| Demo | Verifies the original journal, station stamps and journey count. |

For 0.8.0, check the 19 captures against their hashes in `Builds/AutumnTest/Import/report.json` once generated. Inspect all ten translations of **Select stamps to copy**. Confirm that the guest warning identifies who shares the save and rules out syncing. Compare the remaining marks after each copy.

The 0.8.0 run in `Builds/AutumnTest/Import` passed all five launches and verified 19 images. The 0.7.6 run in `Builds/DetailTest/Import` contains 19 captures. All 19 matched the hashes in `report.json`. The earlier 0.7.5 set is in `Builds/StampTest/Import`.

The probe invokes the game’s own review, selection, confirmation and save methods. It does not physically click the controls or reproduce a live Cloud update. [Separate tests](../Assets/Tests/EditMode/DemoStampTests.cs) simulate changes to the recipient and failed preference writes. Repeat with a controller and mouse, verify the [Windows editions](WindowsQA.md#copy-demo-stamps-by-hand) and test [two Steam accounts on each target](SteamReadiness.md#demo-stamp-copy) before promising the feature to customers.
