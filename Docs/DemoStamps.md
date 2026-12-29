# Bring stamps from the demo

**In the full game, open Travel journal from the title screen. Choose Copy demo stamps or press I.** This option appears when the offline demo on this computer has marks your current profile lacks. Close the demo first. Use the same computer login for both games.

![Six additions offered to the offline profile, including a paper ticket and two seaside stamps](DemoStamps.png)

## Choose what to keep

1. Read the recipient above the list. **Offline** means the local guest profile. For a Steam profile, check the account name. People who share a computer login also share its offline demo. Copy only your own stamps.
2. The green checks start on. Click a mark to exclude it or click again to restore it. With a controller, move the menu pointer and press **A**. A dash means that row adds nothing.
3. Check the number on **Copy stamps**. Use **Cancel** or **Esc** to leave everything as it was. Choose **Copy stamps** or press **Enter** to add the selection. The action is disabled when the list is empty.
4. Check the journal. Reopen **Copy demo stamps** for any marks you skipped. Once you have them all, the option disappears until you earn another eligible stamp in the demo.

![Only the paper souvenir and Shiosai station 03 selected, leaving the line count at two](DemoSelected.png)

## Reading the numbers

In this test the full journal starts with Chiyoda and the Chūō-Sōbu Local. The demo already shares Chiyoda with the full game, so only Marunouchi appears under **Lines**. The journal counter tracks services. Tickets, walks and souvenirs have their own places in the collection.

| Row | Missing from this profile | First copy | Next copy |
| --- | --- | ---: | ---: |
| Lines | M · Marunouchi | 0 | 1 |
| Transfer tickets | 02 · Tokyo to Hibiya | 0 | 1 |
| Ōtemachi on foot | Four-platform walk | 0 | 1 |
| Souvenir ticket | Stamped paper ticket to Tokyo | 1 | 0 |
| Shiosai Line | Station numbers 01 and 03 | 1 | 1 |
| **Items added** | | **2** | **4** |

The first copy keeps the counter at 2/29. The second raises it to 3/29. Both steps together add six marks. The [demo journal](../Assets/Scripts/Tokyo/DemoStampPlan.cs) stays intact. The full game's journey count stays at four in this example, even though the demo recorded fifteen journeys.

![Marunouchi and Chiyoda both stamped after the second selection, with the new paper ticket and completed walking tour](DemoCopied.png)

## What stays separate

The full game accepts at most 17 marks from the local demo. These are four services, eight transfer tickets, the interchange walk, the souvenir ticket and three Shiosai station stamps. The player chooses which ones to add. Completed-journey totals, current trips, player names, appearance, settings, postcards, block lists and chat preferences remain separate. There is no continuous link between the journals and no undo command for stamps already added.

A Steam recipient can sync the resulting collection through [Steam Cloud](Cloud.md#copying-local-demo-stamps). Copying to the offline guest keeps the marks local. Restart after changing accounts. The demo does not identify the owner of a local stamp. Use separate computer logins if that distinction matters.

## Reproduce the Mac check

On an Apple silicon Mac with the [project editor](../ProjectSettings/ProjectVersion.txt), choose a new destination and run the following command from the checkout.

```sh
python3 -B Tools/check_demo_import.py --captures /tmp/nsj-demo-stamps-075
```

The [runner](../Tools/check_demo_import.py) gives the two editions a shared temporary application identity. It checks the identity, disables audio and launches offline. The [probe](../Tools/DemoImportProbe.cs) creates synthetic saves inside this temporary profile. It runs five processes in order.

| Launch | Evidence |
| --- | --- |
| Demo | Writes two lines, a transfer, the walk, paper souvenir and two seaside stamps. |
| Full game | Creates prior progress, preserves a future-format slot and cancels the copy at 1440 × 1080. |
| Full game | Checks that cancellation persisted. Opens all ten translations at 1920 × 1080. Tries an empty selection, then copies two marks followed by the remaining four. |
| Full game | Restores all additions and checks for a duplicate offer. |
| Demo | Verifies the original journal, station stamps and journey count. |

The run in `Builds/StampTest/Import` contains 19 captures and a report with hashes. The probe invokes the game’s own review, selection, confirmation and save methods. It does not physically click the controls. Repeat using a controller and mouse, verify the [Windows editions](WindowsQA.md#copy-demo-stamps-by-hand) and test two real Steam accounts before promising the feature to customers.
