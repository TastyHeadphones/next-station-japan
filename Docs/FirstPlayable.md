# First playable · Tokyo from the train

**Local Mac preview. Paid release on hold.** Use `Start-solo-silent.command` beside the Mac QA ZIP for the solo menu with audio disabled. The ZIP itself contains the regular local test player. Its `macOS/Start-silent.command` starts offline with the group test menu still visible. Opening the app directly skips those switches. The game uses the regular local save profile.

## Two rides to try

1. Choose **Harajuku → Shibuya (JY)** on the solo title screen. In the regular full game select **山手線 Yamanote** and **原宿 Harajuku**. Board toward **渋谷 Shibuya**. Stand beside the sliding doors, clear of the centre seam. Watch the nearer cars fall behind as the train gains speed. Keep looking at the same street through arrival. The [road and railway notes](Tokyo1980.md#ride-from-harajuku-to-shibuya) distinguish playable track from scenery.
2. Start at **大手町 Ōtemachi** on the red Marunouchi Line. Press **K** and choose the first transfer ticket. Follow the coloured signs on foot, board the connecting train and check the stamp after arrival. Try this again after restarting to check that progress survived. Both editions include the interchange.

The driving crew is simulated. Cars follow continuous lanes. Road junctions, facades and traffic are artistic reconstructions. Exterior inspection cameras are for development. Show the actual view through the train doors in the trailer.

## First offer

Start with the free offline Ōtemachi demo. Its four subway lines and eight tickets show the transfer experience. The full game adds the Yamanote ride and other routes for a total of 29 Tokyo services, five walkable interchanges and sixteen tickets. Label train-window footage from the Yamanote **Full game** wherever it accompanies the demo. If testers want to ride outside, measure that separately from whether they finished the transfer.

Sell Standard once, if the evidence supports it. Keep all current routes and journal progress playable offline. Hold the $4.99 Supporter Pack and any new paid districts until demand and costs are known. Keep [Archive Club](../Tools/ArchiveClub.html) disabled, including its $2.99 monthly and $29.99 annual options. No checkout, trial conversion, paid lobby or seat advantage. The [offer design](Commercial.md) covers existing benefits, cancellation and service closure if a future club becomes viable.

## Independent reviews

agy and Claude independently read the offer, club, economics and listing drafts. They saw six Mac stills from the earlier trackside test, including two window views one second apart, before the vehicle revision. Neither played the game or measured frame rate or customer demand. Both recommended a free offline demo first and postponing paid sales, subscriptions and advertised online play.

| Reviewer | Main concern | Proposed test |
| --- | --- | --- |
| agy | Rough streets and uncertain demand relative to the development budget | Test $12.99. After Windows QA, assess whether the demo attracts 10,000 wishlists in 60 days before further major spending. |
| Claude | Native Windows stability and how little of the route catalogue the stills show | Test $9.99 first. On three candidate minimum-spec Windows PCs, require a 30-minute Yamanote ride and every demo ticket without a crash or blocked journey, targeting at least 30 fps at 1080p. |

Treat these as proposed tests. A wishlist count alone cannot establish profitability. Record hardware, graphics setting, frame times, crashes and failed transfers by build. Keep the Windows specification provisional until tested. Use the same gameplay and offer with separate comparable audiences when researching price. Track expressed intent separately from paid orders and refunds.

Under the [sample budget](../Tools/Revenue.html), $9.99 needs 28,741 orders to cover $105,100 including labour. At $12.99 it takes 21,602. With the example regional mix and costs, 7,516 orders at $12.99 match the contribution from 10,000 at $9.99. Keep $9.99 as the planning baseline. Choose $12.99 only if the evidence supports retaining at least that share of orders after repricing. Recalculate with actual costs and regional data. Neither reviewer validated sales.

## Online play and release

The first retail build keeps its full routes and standard account profile. It skips matchmaking, network transport, chat and group menus. The solo shortcut starts a normal free ride. Returning to the main menu or starting a ticket works as usual. Keep host and join tests in a [private Playtest](SteamPlaytest.md). The local silent command bypasses Steam initialization, including Steam identity and Cloud. It does not demonstrate a production single-player configuration. Before selling an offline edition, verify the installed retail build with online entry points disabled, including direct launches, incoming invitations, account changes and saved progress. Keep multiplayer and Cloud claims out of the listing until verified.

The retail restriction is compiled in. A launch option or lobby invitation cannot enable groups. After testing, change the [build policy](../Assets/Scripts/SampleTrip.cs), rebuild and verify both retail platforms privately. For the later online release include player hosting, invitations, joining, mute, block and recovery in Standard. Test two real accounts on separate machines over Steam, in both host directions, with host departure, reconnection, full rooms and incompatible versions. Require [live acceptance checks](Launch.md#required-acceptance-checks-before-advertising-multiplayer) before enabling the feature. Simulated host changes only exercise local behaviour.

## Reproduce a local Mac preview

Use a trusted full-game Studio build from the same checkout and a new destination. Keep the Studio job ID and source revision alongside the output. On the development Mac, with the game closed, run the following from the project root.

```sh
python3 -B Tools/studio_mac_preview.py /path/to/Player.app Builds/MacPreview
```

The tool checks the ad-hoc signature, works on a disposable copy, adds the ten Mac localizations, includes the guide and licenses and verifies the ZIP against the staged files. It extracts the ZIP, launches the game offline with sound disabled, checks Metal startup and shutdown, then saves a checksum in `preview.json`. This uses the local game profile. The ZIP excludes the test log and build backups. Only ordinary full-game builds belong here. Use the regular release process for a demo, Playtest or distribution build.

## Publisher handoff

1. Confirm the publishing entity, asset rights, target hardware, available budget, support address and privacy terms.
2. Complete Steamworks onboarding with the account owner. Supply numeric app and depot IDs for the full game and demo, and separate Playtest IDs for online testing. Keep credentials, signing material, banking and tax details private.
3. Arrange native Windows machines, independent testers and language review. Use the [deployment guide](SteamDeployment.md) to rebuild both editions from the same approved revision. Sign locally, notarize the Mac release, verify installs, updates, saves and rollback on private branches.
4. Approve the demo page, territory pricing and release timing after checking results. Review [remaining account-holder actions](Launch.md#decisions-and-actions-for-the-account-holder) before submission. No local preview is a Steam upload.
