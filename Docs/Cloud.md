# Steam Cloud progress

The full game reconciles two existing progress files through Steam Remote Storage. Both use the original names and formats. The publisher needs to configure the Steamworks quota for both files and test on an entitled private branch before advertising Steam Cloud. No operator service is involved.

| Steam file | Existing format | Reconciliation |
| --- | --- | --- |
| `shiosai-passport-v1.bin` | Two little-endian 32-bit integers on the desktop targets, eight bytes total | Union of the three Shiosai stamp bits and the larger completed-journey count. Reject bits outside 0–7 or a count outside 0–100,000,000. |
| `tokyo-journal-v1.txt` | Up to 512 ASCII bytes of comma-separated line codes, `@O` for the Ōtemachi walk and `@T` plus each stable ticket ID | Union of known entries. Order and duplicate entries are harmless. An empty token, unknown code, unknown ticket or invalid encoding leaves the entire remote record untouched. |

The complete 0.5.3 Tokyo journal uses 357 of the 512 bytes with all 29 services, the Ōtemachi walk and fourteen stamps. IDs `otemachi-shimbashi` and `shin-nihombashi-ginza` extend the existing set. Older saves need no migration. Before rolling back a branch, test that an older client preserves unfamiliar remote entries.

**Scope.** Steam profiles use the signed-in account’s existing local keys. A Steam session that loses connectivity or has Cloud disabled keeps saving to that account on this computer. If Steam does not initialize, the offline guest profile stays separate. Guest progress is never imported into another person’s Steam account. The offline demo has its own local profile. The demo, local transport, forced offline mode and test App ID 480 cannot sync to Steam Cloud. A changed account or App ID suspends reconciliation. Restart the game after switching accounts.

**Steam Playtest.** The [private trial](SteamPlaytest.md) uses local keys under `SteamPlaytest.<app>.<user>.` and the same two file names within the Playtest’s separate Steam app. Configure and test its quotas separately. The Playtest requires successful Steam initialization and an access check at launch. An unauthorized launch cannot open the paid game's journal. Test both accounts after switching products and confirm the trial stamps stay in the trial.

**Test-machine caution.** From version 0.4.6 onward, test App IDs 0 and 480 use isolated local profiles. Legacy builds using App ID 480 wrote local progress under the same Steam account key as the full game. A later full-game launch under that account can import those test stamps into its own Cloud save. Use a clean OS profile for release verification. Keep any existing test-machine saves backed up and separate from retail play.

**What is saved.** Only the stamps, completed-journey count and journal entries above sync. An unfinished trip, current seat, appearance, graphics, chats, mutes and blocks are outside these files. The journey count spans both worlds. The maximum rule avoids counting the same trip twice. Two independent offline gains from the same prior total can overlap, so the merged count may be lower than the combined number of trips. Distinct stamps survive union.

## What happens on a save

At startup the game loads both local records before comparing them with the Steam client’s cache. Each file has its own retry state. A failed passport read cannot block a valid journal. A valid merge updates the live game and writes new progress to the local profile before a remote replacement is attempted.

In 0.4.6 the canonical journal with all 29 services, the walk and 12 ticket stamps occupies 312 bytes. The two new IDs are `@Tsuidobashi-kanda` and `@Takihabara-yotsuya`. Ticket numbers are absent from the save format.

An older reader may recognize only some tickets in a newer local journal. It keeps the original `TokyoJournal1` preference intact, imports recognized entries and writes subsequent gains under the same profile in `TokyoJournal1.1` if needed. Each launch reads consecutive numbered slots through the first unused slot. It chooses the first fully understood or unused slot for saves. A compatible reader can thus collect the combined progress in the original slot again. These extra local keys never create extra Steam files. Builds predating this safeguard cannot read the numbered slots.

A progress save reads the corresponding remote file again. An absent file can be created only when the store reports both absence and zero size, the current session has never seen it and there is actual progress to save. An existing empty, oversized, truncated, unreadable or unsupported file cannot be overwritten. If a previously seen file disappears, the current session waits for it to reappear. The game rechecks identity, availability and byte contents before writing. It skips writes when the remote copy already contains all progress.

A failed attempt retries after 5, 10, 20, 40 and then 60 seconds while the game runs. Further saves during the outage retain the latest local progress without bypassing the delay. A normal shutdown attempts a final comparison before closing Steam. A later launch compares local progress again even if the previous process quit unexpectedly.

`Journey.PassportSync` and `Journey.JournalSync` expose the latest per-file result for diagnostics. `Pending` means queued and `Unavailable` includes disabled Cloud or a different identity. `Unverified`, `LocalFailure` and `WriteFailure` produce a warning when the status changes. Warnings identify the file and failure category without account IDs or file contents. `Current` means the last comparison or cache write succeeded. The game has no server-side confirmation that another computer received it.

## Limits and release checks

- The Steam client mediates storage. The final comparison and write are separate calls. A concurrent change in that gap, a stale cache, a conflict resolved outside the game or a false absence reported consistently by the client can still lose information. Finish synchronization on one device before starting another.
- The old formats have no checksum. A damaged file that still decodes to valid progress can pass validation. A future ticket ID blocks replacement by an older reader. Preserve both copies and use a compatible build to investigate. Do not delete an unfamiliar file to clear the warning.
- The local profile is also a source for recovery. Uninstalling, clearing preferences or losing the device before a successful sync may lose pending progress. Local preference storage is independent of Steam and provides no transactional durability guarantee.
- The two files reconcile independently. A crash may leave one newer than the other. Small synchronous file calls can stall a frame on a slow client. Measure on each target and test a prolonged outage.

[Edit Mode tests](../Assets/Tests/EditMode/CloudProgressTests.cs) use a deterministic memory store. They exercise both formats, account changes, malformed or short reads, disabled Cloud, exceptions, conflicting writes, local persistence failures and retries. They never open Steam or modify a real profile.

Before release, use authorized test accounts and expendable progress on two machines. Verify clean restoration, an offline gain on each machine, the same stamp on both, enabling Cloud after a disabled session, a quota failure and recovery, an account switch, a forced exit and a normal restart. Check the Steam client’s conflict handling separately. Confirm the demo and guest progress stay isolated. Record the actual app, build and devices alongside outcomes. Keep private account details and raw saves out of reports.
