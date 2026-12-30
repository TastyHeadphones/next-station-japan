"""Offline checks for walk continuity. Never opens a player or a media device."""
import hashlib
import io
import math
from pathlib import Path
import tempfile
import unittest

if __package__:
    from . import check_uncut as uncut
else:
    import check_uncut as uncut


def sample(**changes):
    data = io.StringIO()
    data.write("frame,clock,eyeX,eyeY,eyeZ,yaw,pitch,zone,trainZ,open,board,hud,used,travel,speed,guide,paper,doorInView\n")

    def ease(low, high):
        f = min(1, max(0, (s-low)/(high-low)))
        return f*f*(3-2*f)

    for i in range(2370):
        s = i/30
        v = max(0, min(1, (s-24)/5))
        z = -55.4 + (55.4-23/3)*(min(s, 24)+5*(v-v**3*(1-.5*v)))/26.5
        x = -6.15 + 1.58*ease(11, 15) + 1.66*ease(24, 30)
        y = 1.609 + sum(2.64*max(0, min(1, (d-z)/5.12)) for d in (-36, -42.08))
        zone = "hall" if z < -47.2 else "stair" if z < -36 else "platform"
        yaw = (2-4*ease(0, 4)+17*ease(9, 14)+13*ease(14, 16)-15*ease(17, 21)
               +56*ease(21, 27)+24*ease(26, 33))
        pitch = 4 + 17*ease(2, 6)-19*ease(8, 12)+3*ease(18, 24)-4*ease(26, 33)
        train, door = .475*max(0, 26-s)**2, ease(26.7, 28.3)-ease(66.2, 67.8)
        if 32 <= s < 33.2:
            zone = "door"
            f = (s-32)/1.2
            ratio = 3.6*f*f if f < 1/6 else (1-3.6*(1-f)**2 if f > 5/6 else 1.2*f-.1)
            yaw = 91.59+(180-91.59)*ease(32, 33.2)
            pitch = 1.18+.82*ease(32, 33.2)
            x = -2.91+2.63*ratio
        elif s >= 33.2:
            zone = "saloon"
            x = -.28+.28*ease(33.3, 34.8)+.25*ease(51, 56)
            z = -23/3-4.89*ease(33.3, 40)-1.94*ease(41, 47)+(-17+23/3+6.83)*ease(47, 54)
            yaw = (180-10*ease(33.3, 36)-28*ease(36, 41)+73*ease(41, 47)-25*ease(47, 51)
                   +75*ease(51, 57)+17*ease(57, 62)-16*ease(62, 66)+7*ease(66, 71)+25*ease(71, 80))
            pitch = (2+20*ease(33.3, 40)+4*ease(40, 45)-16*ease(45, 51)
                     -9*ease(51, 58)-8*ease(58, 62)+11*ease(62, 66)-2*ease(66, 80))
        t = max(0, s-69)
        ramp = 17.5/.68
        travel = 8.75*(t-ramp/math.pi*math.sin(math.pi*t/ramp))
        speed = 8.75*(1-math.cos(math.pi*t/ramp))
        values = [100+i, 95+s, x, y, z, yaw, pitch, zone, train, door, int(door > .97 and s < 32),
                  int(28 <= s < 33 or s >= 74), int(i == 960), travel, speed,
                  int(37 < s < 41), int(44 < s < 48), int(s > 56)]
        for k, (at, value) in changes.items():
            if i == at:
                values[int(k)] = value
        data.write(",".join(map(str, values))+"\n")
    data.seek(0)
    return data


class UncutTest(unittest.TestCase):
    def test_continuous_take(self):
        stats = uncut.inspect_walk(sample())
        self.assertEqual(stats["arrivalFrame"], 780)
        self.assertLess(stats["maxTurnDegrees"], 3.85)
        self.assertLess(stats["maxStepMetres"], .091)
        self.assertGreater(stats["distance3DMetres"], 59)
        self.assertEqual(stats["boardingMetres"], 2.63)
        self.assertEqual(stats["departureFrame"], 2071)
        self.assertGreater(stats["endSpeedMps"], 5)

    def test_discontinuities(self):
        for field, at, value in [
            (0, 200, 301), (1, 150, 100.03), (2, 100, 0), (3, 200, "nan"),
            (4, 200, -10), (5, 500, 60), (7, 50, "platform"), (8, 70, 0),
            (9, 700, .01), (10, 780, 1), (11, 850, 0)
        ]:
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                uncut.inspect_walk(sample(**{str(field): (at, value)}))

    def test_boarding_and_departure(self):
        for field, at, value in [
            (2, 960, -.29-1), (5, 960, 91), (12, 960, 0), (12, 961, 1), (10, 990, 1),
            (7, 1000, "platform"), (4, 1370, -8), (9, 1900, .98), (17, 2002, 0),
            (13, 2005, .01), (14, 2010, .01), (9, 2120, .02), (13, 2330, 0), (14, 2330, 0)
        ]:
            with self.subTest(field=field, frame=at), self.assertRaises(RuntimeError):
                uncut.inspect_walk(sample(**{str(field): (at, value)}))

    def test_doorway_is_not_exempt_from_continuity(self):
        for field, at, value in [(2, 960, -.28), (5, 960, 180), (2, 973, -2.5),
                                  (4, 978, -7.4), (7, 968, "saloon"), (7, 996, "platform"),
                                  (9, 980, .85), (5, 978, 155), (3, 970, 1.9)]:
            with self.subTest(field=field, frame=at), self.assertRaises(RuntimeError):
                uncut.inspect_walk(sample(**{str(field): (at, value)}))

    def test_both_readers(self):
        for col in (15, 16):
            rows = [r.split(",") for r in sample()]
            for row in rows[1:]:
                row[col] = "0"
            with self.assertRaisesRegex(RuntimeError, "Missing close view"):
                uncut.inspect_walk([",".join(row) for row in rows])

    def test_cut_short(self):
        with self.assertRaises(RuntimeError):
            uncut.inspect_walk(sample().readlines()[:-1])


def central_sample():
    # Piecewise path through the same gates. Model the stair elevations
    # separately from the route in UncutProbe, including both train frames.
    marks = [(0, .59, 28.5), (279, .59, 52.59), (981, -60, 52.59),
             (1200, -60, 33.71), (1439, -60.933, 14.018), (1458, -62.1, 13), (1538, -69, 13),
             (1650, -69, 3.88), (1712, -69, -1.5), (1760, -72.8, -1.5), (1800, -72.8, -1.5)]
    stops = [(0, "M,2,0,0"), (6, "M,2,0,1"), (53, "M,1,0,1"), (99, "M,1,0,0"),
             (340, "M,1,1,0"), (1058, "M,1,1,1"), (1112, "M,2,1,1"), (1220, "M,3,1,1"),
             (1232, "JO,3,1,1"), (1328, "JO,4,1,1"), (1383, "JO,4,1,0"),
             (1607, "JO,4,0,1"), (1649, "JO,5,0,1"), (1696, "JO,5,0,0")]
    out = ["frame,clock,eyeX,eyeY,eyeZ,yaw,pitch,line,level,hall,stair,track"]
    for (start, a, b), (end, c, d) in zip(marks, marks[1:]):
        for i in range(start, end):
            t = (i-start)/(end-start)
            x, z = a+t*(c-a), b+t*(d-b)
            if i < 279:
                y = max(-4, min(0, (z-37)*.5))
            else:
                y = min(0, max(-14, (z-46)*.5)) + min(0, max(-4, (z-8)*.5))
            state = next(key for n, key in reversed(stops) if n <= i)
            out.append(f"{i},{i/30},{x},{y+1.609},{z},{-102*i/1799},3,{state},1")
    return out


class TokyoTests(unittest.TestCase):
    def test_platform_card_follows_the_walk_receipt_and_keeps_both_originals(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            files = {i: folder / f"{i:04d}.jpg" for i in (495, 1695, 1696, 1697)}
            for i, p in files.items():
                p.write_bytes(str(i).encode())
            report = {"walk": uncut.inspect_central(central_sample())}
            for index in (1696, 1697):
                report["walk"]["platformFrame"] = index
                uncut.publish_tokyo_stills(files, folder, report)
                for name, key, frame in (("Tokyo.jpg", "stillSha256", 495),
                                         ("TokyoB5.jpg", "platformSha256", index)):
                    data = (folder / name).read_bytes()
                    self.assertEqual(data, files[frame].read_bytes())
                    self.assertEqual(hashlib.sha256(data).hexdigest(), report[key])

    def test_real_route_in_both_frames(self):
        result = uncut.inspect_central(central_sample())
        self.assertEqual(result["platformFrame"], 1696)
        self.assertEqual(result["arcadeFrame"], 495)

    def test_invalid_sample(self):
        for frame, col, value in [(400, 0, "401"), (400, 1, "0"), (400, 2, "nan"), (899, 3, "-18"),
                                  (735, 5, "65"), (1200, 7, "JO"), (1675, 8, "4"),
                                  (1324, 9, "0"), (1100, 10, "0"), (1571, 11, "-1")]:
            with self.subTest(frame=frame, col=col):
                data = central_sample()
                row = data[frame+1].split(",")
                row[col] = value
                data[frame+1] = ",".join(row)
                with self.assertRaises(RuntimeError):
                    uncut.inspect_central(data)

    def test_short_take(self):
        with self.assertRaises(RuntimeError):
            uncut.inspect_central(central_sample()[:-1])


if __name__ == "__main__":
    unittest.main()
