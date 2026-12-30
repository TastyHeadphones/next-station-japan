"""Offline checks for walk continuity. Never opens a player or a media device."""
import io
import unittest

if __package__:
    from . import check_uncut as uncut
else:
    import check_uncut as uncut


def sample(**changes):
    data = io.StringIO()
    data.write("frame,clock,eyeX,eyeY,eyeZ,yaw,pitch,zone,trainZ,open,board,hud\n")

    def ease(low, high):
        f = min(1, max(0, (s-low)/(high-low)))
        return f*f*(3-2*f)

    for i in range(960):
        s = i/30
        v = max(0, min(1, (s-24)/5))
        z = -55.4 + (55.4-23/3)*(min(s, 24)+5*(v-v**3*(1-.5*v)))/26.5
        x = -6.15 + 1.58*ease(11, 15) + 1.66*ease(24, 30)
        y = 1.609 + sum(2.64*max(0, min(1, (d-z)/5.12)) for d in (-36, -42.08))
        zone = "hall" if z < -47.2 else "stair" if z < -36 else "platform"
        yaw = (2-4*ease(0, 4)+17*ease(9, 14)+13*ease(14, 16)-15*ease(17, 21)
               +56*ease(21, 27)+24*ease(26, 33))
        pitch = 4 + 17*ease(2, 6)-19*ease(8, 12)+3*ease(18, 24)-4*ease(26, 33)
        train, door = .475*max(0, 26-s)**2, ease(26.7, 28.3)
        values = [100+i, 95+s, x, y, z, yaw, pitch, zone, train, door, int(door > .97), int(i >= 840)]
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
        self.assertLess(stats["maxTurnDegrees"], 1)
        self.assertLess(stats["maxStepMetres"], .07)
        self.assertGreater(stats["distance3DMetres"], 49)

    def test_discontinuities(self):
        for field, at, value in [
            (0, 200, 301), (1, 150, 100.03), (2, 100, 0), (3, 200, "nan"),
            (4, 200, -10), (5, 500, 60), (7, 50, "platform"), (8, 70, 0),
            (9, 700, .01), (10, 780, 1), (11, 850, 0)
        ]:
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                uncut.inspect_walk(sample(**{str(field): (at, value)}))

    def test_cut_short(self):
        with self.assertRaises(RuntimeError):
            uncut.inspect_walk(sample().readlines()[:-1])


if __name__ == "__main__":
    unittest.main()
