"""Synthetic transfer traces. No player, video encoder or OS input."""
import io
import unittest

if __package__:
    from . import check_river as river
else:
    import check_river as river


def trace():
    lines = [','.join(river.HEADER)]
    for i in range(river.FRAMES):
        t = i/river.FPS
        x = (-5.19 - 2.34*min(1,t/9) + 16.51*max(0,min(1,(t-18)/11))
             + 2.85*max(0,min(1,(t-38)/9)))
        z = 43 + 33.5*(min(t/18,1)-max(0,min(1,(t-29)/19)))
        y = 1.609 + max(0,min(4,(z-64)/2))
        line = 'JB,1,3' if t<29 or z>=72 else 'JB,-1,2' if x<=10.08 else 'JC,1,1'
        train = min(t-42.5,0) if line.startswith('JC') else 0
        door = max(0,min(1,t-42.5)) if line.startswith('JC') else int(t<21)
        board = int(t<1 or t>47.5)
        lines.append(f'{i+11},{1+t:.6f},{x},{y},{z},{(t*4-5)%360},0,{line},{train},{door},{board}')
    return lines


class RiverWalk(unittest.TestCase):
    def validate(self, lines):
        return river.inspect_walk(io.StringIO('\n'.join(lines)))

    def test_crosses_two_flights_reverses_axis_and_ends_at_open_door(self):
        result = self.validate(trace())
        self.assertEqual(list(result['phaseFrames']), ['local', 'up', 'bridge', 'down', 'rapid'])
        self.assertEqual(list(result['trackFrames']), ['3', '2', '1'])
        self.assertEqual(result['rapidArrivalFrame'], 1275)

    def test_missing_frame_and_unrealistic_clock(self):
        lines = trace()
        with self.assertRaisesRegex(RuntimeError, 'frame or altered'):
            self.validate(lines[:80]+lines[81:])
        self.mutation(150, 'clock', '8', 'altered clock')

    def mutation(self, index, field, value, reason):
        lines = trace()
        values = lines[index+1].split(',')
        values[river.HEADER.index(field)] = value
        lines[index+1] = ','.join(values)
        with self.assertRaisesRegex(RuntimeError, reason):
            self.validate(lines)

    def test_discontinuities_and_invalid_samples(self):
        self.mutation(640, 'x', '4', 'Discontinuous')
        self.mutation(222, 'yaw', '180', 'Discontinuous')
        self.mutation(951, 'pitch', 'NaN', 'Invalid state')
        self.mutation(230, 'y', '1.57', 'walkable floor')

    def test_wrong_target_cannot_pass_as_boardable(self):
        self.mutation(1300, 'direction', '-1', 'Invalid state')
        self.mutation(1268, 'board', '1', 'boarding prompt')
        self.mutation(1499, 'board', '0', 'Incomplete')
        self.mutation(1499, 'trainZ', '1', 'Invalid state')


if __name__ == '__main__':
    unittest.main()
