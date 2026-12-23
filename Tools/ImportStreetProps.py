"""Run beside the 1k Poly Haven .gltf and .bin pairs with numpy and fast-simplification.
Outputs use the same packed colour, material and three float3 vertices as CityShells.
"""
from pathlib import Path
import json
import numpy as np
import fast_simplification as simplify

OUTPUT = Path(__file__).resolve().parents[1] / "Assets/WeatherLab/Station/Resources"


def read_model(name):
    model = json.loads(Path(name + ".gltf").read_bytes())
    raw = Path(name + ".bin").read_bytes()

    def read(index):
        a = model["accessors"][index]
        view = model["bufferViews"][a["bufferView"]]
        dtype = {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]]
        width = 3 if a["type"] == "VEC3" else 1
        start = view.get("byteOffset", 0) + a.get("byteOffset", 0)
        assert not view.get("byteStride")
        return np.frombuffer(raw, dtype, a["count"] * width, start).reshape(-1, 3)

    return [(read(p["attributes"]["POSITION"]), read(p["indices"]))
            for p in model["meshes"][0]["primitives"]]


def reduce_mesh(part, limit):
    v, f = part
    # Merge UV seams before reducing. The game uses vertex colours for these props.
    points, inverse = np.unique(v.round(5), axis=0, return_inverse=True)
    faces = inverse.ravel()[f]
    p, t = simplify.simplify(points.astype(float), faces.astype(np.int32), target_count=limit)
    return p[t]


def write(name, parts):
    with (OUTPUT / (name + ".bytes")).open("wb") as stream:
        for triangles, rgb, material in parts:
            packed = np.empty(len(triangles), dtype=[("t", "<u4"), ("v", "<f4", (3, 3))])
            packed["v"] = triangles
            packed["t"] = (material << 24) | rgb
            assert np.isfinite(triangles).all()
            stream.write(packed.tobytes())
        print(name, stream.tell() // 40, "triangles")


def tree():
    branch, leaves, trunk = read_model("tree_small_02")
    rng = np.random.default_rng(42)
    # Sample leaf locations and make clusters, with a shorter prefix for mobile.
    centers = leaves[0][rng.choice(len(leaves[0]), 1600, replace=False)]
    size = rng.uniform(.11, .26, (len(centers), 1))
    u = rng.normal(size=centers.shape)
    u /= np.linalg.norm(u, axis=1, keepdims=True)
    v = np.cross(u, rng.normal(size=centers.shape))
    v /= np.linalg.norm(v, axis=1, keepdims=True)
    triangles = np.stack((centers + u * size, centers + (.85*v-.5*u)*size,
                          centers - (.85*v+.5*u)*size), axis=1)
    colours = rng.choice([0x3c642b, 0x5d832e, 0x829e3d, 0x668d37, 0x537a39], len(centers))
    write("StreetTree", [(reduce_mesh(trunk, 394), 0x615040, 3),
                     (reduce_mesh(branch, 592), 0x564633, 3),
                     (triangles, colours, 13)])


if __name__ == "__main__":
    tree()
    iron, glass, _ = read_model("street_lamp_01")
    write("Lamp", [(reduce_mesh(iron, 670), 0x273333, 3),
                   (reduce_mesh(glass, 82), 0xc3bbb0, 4)])
