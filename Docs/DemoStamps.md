# Bring stamps from the demo

**In the full game, open Travel journal from the title screen. Choose Copy demo stamps or press I.** This option appears when the offline demo on this computer has marks your current profile lacks. Close the demo first. Use the same computer login for both games.

![Six missing stamps offered to the offline profile, including a paper ticket and two seaside stamps](DemoStamps.png)

## Choose what to keep

1. On **Select stamps to copy**, check the recipient above the list. Everyone using this computer login shares the demo and a separate full-game **Offline guest · This computer only** journal. The guest journal never syncs, even if you later sign in to Steam. If the recipient is a Steam account, check the displayed name. Copy only your own stamps.
2. **Every box starts empty each time you open the list.** Click a stamp to add a green check or click again to remove it. With a controller, move the pointer and press **A**. With a keyboard, press **Tab** to outline a stamp, then **Space** to toggle its check. **Shift+Tab** moves back. Left and right move through the list. Up and down skip empty rows. The outline alone adds nothing.
3. Check the number on **Copy stamps**. A dash means that row adds nothing. With no checks, **Select at least one stamp** replaces the action and pressing **Enter** does nothing. Choose **Copy stamps** or press **Enter/Return** to add the checked items. **Cancel**, **Esc** or controller **B** discards your selection without changing either journal.
4. Check the journal. Reopen **Copy demo stamps** for any marks you skipped. Even if only one stamp remains, you must check it before copying. Once you have them all, the option disappears until you earn another eligible stamp in the demo.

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

**Browsing does not earn a stamp.** In the demo, the [enlarged guide](Ochanomizu.md#read-the-enlarged-tickets) shows printed stamps for journeys you can preview. Pressing **A** there opens the highlighted example. **LB** and **RB** move between examples. Only a journey you complete can add its transfer stamp to the journal.

## If the review closes

If a late Cloud update adds a mark while you are choosing, the selection may no longer describe what is missing. The game closes that review instead of applying your checks to a changed list. If **Couldn’t save** appears, return to the title, reopen **Travel journal** and check the recipient and missing marks again. An item that already arrived through Cloud will be absent from the new offer.

If the Steam account changes or the game can no longer verify it, use **Quit**. Confirm the intended account in Steam and start the game from its library. A restart is required even if you switch back. Review the stamps again before copying.

## Reproduce the Mac check

On an Apple silicon Mac with the [project editor](../ProjectSettings/ProjectVersion.txt), choose a new destination and run the following command from the checkout.

```sh
python3 -B Tools/check_demo_import.py --captures /tmp/nsj-demo-stamps-check
```

The [runner](../Tools/check_demo_import.py) gives the two editions a shared temporary application identity. It checks the identity, disables audio and launches offline. The [probe](../Tools/DemoImportProbe.cs) creates synthetic saves inside this temporary profile. It runs five processes in order.

| Launch | Evidence |
| --- | --- |
| Demo | Writes two service marks, a transfer, the walk, paper souvenir and two seaside stamps. |
| Full game | Creates prior progress, preserves a future-format slot, tries confirming without a check and cancels a selected walk at 1440 × 1080. |
| Full game | Checks that cancellation persisted. Opens all ten translations at 1920 × 1080. In each, tries confirming an empty selection, checks one item and cancels. Exercises keyboard navigation, checks and clears an item, then copies two marks. Verifies that the four remaining stamps start unchecked before explicitly selecting them. |
| Full game | Restores all additions and checks for a duplicate offer. |
| Demo | Verifies the original journal, station stamps and journey count. |

Check the 19 captures against the hashes in the destination’s `report.json`. Inspect each language’s opening view for empty boxes, an unchanged service count and the guest warning about shared local progress. In `Empty.png` only the keyboard outline should remain after clearing a check. Compare `Selected.png` (two checked), `Partial.png` (journal after copying two) and `Remaining.png` (the other four explicitly checked on a new visit).

The 0.8.7 silent Mac trial passed all five launches. The 19 images in `Builds/ThresholdTest/Import` include the ten empty selections, cancel and restore checks, and a merge with existing stamps. See `report.json` in that folder. Separately, use the packaged demo in `Builds/ThresholdDemo` and full game in `Builds/ThresholdTest` for the [manual check](WindowsQA.md#copy-demo-stamps-by-hand). After earning ticket 02 in the demo, browse both sides with a controller and inspect ticket 12. Confirm that the demo journal still has only 02 among its transfer stamps. In the full game, only 02 should appear on the transfer row and its box should be empty. Cancel with **B** and check again.

The 0.8.6 Mac probe completed all five launches. All ten languages opened with empty selections. All 19 image hashes match `Builds/MitaTest/Import/report.json`. The probe used temporary saves with no Steam connection. The separate [rollback plan](InstallRehearsal.md) for that version called for a 0.8.5 demo save in the 0.8.6 full game.

Earlier Mac reports are in `Builds/TailorTest/Import/report.json` for 0.8.5 and `Builds/GazeTest/Import/report.json` for 0.8.4.

The five launches in 0.8.3 passed. See `Builds/VistaTest/Import/report.json` on the development Mac. All ten language checks started with no stamps selected. Cancel, empty confirmation, keyboard toggling and a second review after copying two marks all passed.

Earlier captures show the former defaults. The 0.8.2 run in `Builds/LumenTest/Import` passed all five launches and verified 19 images. The 0.7.6 run in `Builds/DetailTest/Import` contains 19 captures. All 19 matched the hashes in `report.json`. The earlier 0.7.5 set is in `Builds/StampTest/Import`.

The probe invokes the game’s review, navigation, selection, confirmation and save methods. It does not send device input or reproduce a live Cloud update. [Separate tests](../Assets/Tests/EditMode/DemoStampTests.cs) cover all 17 positions, single remaining marks, recipient changes and failed preference writes. Repeat with a keyboard, controller and mouse, verify the [Windows editions](WindowsQA.md#copy-demo-stamps-by-hand) and test [two Steam accounts on each target](SteamReadiness.md#demo-stamp-copy) before promising the feature to customers.
