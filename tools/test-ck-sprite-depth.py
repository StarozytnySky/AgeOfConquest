"""Independent numerical model of tactical depth clipping; not a Unity GPU test."""
import itertools
import math
import unittest


def dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def basis(pitch, yaw):
    p, y = map(math.radians, (pitch, yaw))
    return ((math.cos(p)*math.sin(y), -math.sin(p), math.cos(p)*math.cos(y)),
            (math.sin(p)*math.sin(y), math.cos(p), math.sin(p)*math.cos(y)),
            (math.cos(y), 0., -math.sin(y)))


def model(w, h, focus, pitch, yaw, zoom, aspect):
    forward, up, right = basis(pitch, yaw)
    distance = math.hypot(2*w, 2*h)
    camera = tuple(x-distance*f for x, f in zip(focus, forward))
    near, far = .1, distance*3
    ceiling = 7.
    aabb = -dot(camera, forward)-abs(forward[0])*w-abs(forward[2])*h-abs(forward[1])*ceiling
    viewport = (camera[1]-zoom*(abs(up[1])+aspect*abs(right[1]))-ceiling)/-forward[1]
    nearest = max(aabb, viewport)
    scale = min(1., (nearest-near-.25)/(far-near))
    return camera, forward, up, right, near, far, nearest, scale


class SpriteDepthTests(unittest.TestCase):
    def test_supported_tactical_envelopes(self):
        for size, pitch, yaw, zoom, aspect, focus_sign in itertools.product(
                (1, 2, 4, 8), (20, 45, 80), (0, 45, 90, 135, 225, 315),
                (10, 18, 32), (4/3, 16/9, 3440/1440), (-1, 0, 1)):
            w, h = 48*size, 32*size
            _, _, _, _, near, far, nearest, scale = model(
                w, h, (w*focus_sign, 0, h*focus_sign), pitch, yaw, zoom, aspect)
            self.assertGreater(scale, 0)
            self.assertLess(scale, 1)
            self.assertLess(near+(far-near)*scale, nearest)
            self.assertGreater(near+(far*.6-near)*scale, near+(far*.3-near)*scale)

    def test_visible_ground_samples(self):
        for size, pitch, yaw, zoom, focus_sign in itertools.product(
                (1, 8), (20, 45, 80), (0, 45, 135, 225), (10, 32), (-1, 0, 1)):
            w, h = 48*size, 32*size
            aspect = 16/9
            camera, forward, up, right, near, far, nearest, scale = model(
                w, h, (w*focus_sign, 0, h*focus_sign), pitch, yaw, zoom, aspect)
            # Independently intersect viewport rays with flat height slices and reject
            # points outside the map. Any ground triangle lies inside the same AABB.
            for sx, sy, height in itertools.product((-1, -.5, 0, .5, 1), (-1, 0, 1), (-6, 0, 6, 7)):
                ray = tuple(c+zoom*(sx*aspect*r+sy*u) for c, r, u in zip(camera, right, up))
                d = (height-ray[1])/forward[1]
                x, _, z = (r+d*f for r, f in zip(ray, forward))
                if abs(x) <= w and abs(z) <= h and near <= d <= far:
                    self.assertGreaterEqual(d+1e-8, nearest)
                    self.assertGreater(d, near+(far-near)*scale)

    def test_crop_below_anchor(self):
        camera, forward, up, _, near, _, _, scale = model(48, 32, (0,0,0),45,45,18,16/9)
        bottom = tuple(o-u*(584-300)/44-f*.02 for o,u,f in zip((0,.08,0),up,forward))
        self.assertLess(bottom[1],0)
        original = dot(tuple(b-c for b,c in zip(bottom,camera)),forward)
        ground = original-bottom[1]/forward[1]
        self.assertGreater(original,ground)
        self.assertLess(near+(original-near)*scale,ground)

    def test_platform_depth_conventions(self):
        for near, far in ((1,0),(0,1),(-1,1)):
            scale=.1
            first=near+(far-near)*.25
            second=near+(far-near)*.75
            first=near+(first-near)*scale
            second=near+(second-near)*scale
            self.assertLess(abs(first-near),abs(second-near))


if __name__ == '__main__':
    unittest.main()
