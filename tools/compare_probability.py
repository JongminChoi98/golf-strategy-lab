"""Compare the ordered GSL v0.4 exports and audit each stream independently (Python 3.10+)."""
import csv
import itertools
import json
import math
import statistics
import sys
from collections import Counter
from pathlib import Path

SURFACES = ("Green", "Fairway", "Rough", "BareGround")
LIES = SURFACES[1:]
SHOTS = ("Putting", "BumpAndRun", "Pitch", "Lob")
LIMITS = dict(normal=1e-10, angle=1e-10, position=1e-4, velocity=1e-4,
              spin=1e-3, displacement=1e-4, time=1e-4, statistic=1e-4)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def splitmix(seed):
    mask = 2**64 - 1
    while True:
        seed = (seed + 0x9E3779B97F4A7C15) & mask
        x = seed
        x = ((x ^ (x >> 30)) * 0xBF58476D1CE4E5B9) & mask
        x = ((x ^ (x >> 27)) * 0x94D049BB133111EB) & mask
        yield x ^ (x >> 31)


def normals(seed):
    stream = splitmix(seed)
    while True:
        x, y = ((next(stream) >> 11) / 2**52 - 1 for _ in range(2))
        s = x*x + y*y
        if 0 < s < 1:
            z = x * math.sqrt(-2*math.log(s)/s)
            if abs(z) <= 3:
                yield z


def cases():
    for profile, power, aim, count in (("Standard", .75, 0, 1000), ("Wide", 1, 30, 5000)):
        for lie in LIES:
            for shot in SHOTS:
                yield f"{profile}.{lie}.{shot}", lie, shot, power, aim, profile, 2026, count
    for name, seed, count in (("repeat", 2026, 1000), ("prefix", 2026, 100), ("otherSeed", 71, 100)):
        yield name, "Fairway", "Pitch", .75, 0, "Standard", seed, count
    yield "narrow", "Rough", "BumpAndRun", .5, -15, "Narrow", 71, 100
    yield "fixed", "Fairway", "Pitch", .75, 0, "NoVariation", 2026, 100
    yield "zero", "Rough", "Lob", 0, 0, "Wide", 2026, 100
    yield "partial", "BareGround", "Pitch", 1, 30, "Standard", 71, 1000
    yield "outside", "BareGround", "Pitch", 1, 30, "NoVariation", 71, 100
    yield "failure", "Fairway", "Pitch", .75, 0, "Standard", 9, 5
    yield "sticking", "Rough", "Lob", .75, 0, "Wide", 41, 100
    yield "stickingBare", "BareGround", "Lob", .75, 0, "Wide", 41, 100
    yield "wideUI", "Fairway", "Pitch", .75, 0, "Wide", 71, 5000
    yield "exitRegression", "Fairway", "Pitch", .75, 0, "Wide", 2026, 5000


def audit(path, report):
    with path.open(encoding="utf-8-sig", newline="") as file:
        rows = csv.reader(file)
        stream = splitmix(0)
        for i in range(1024):
            require(next(rows) == ["R", str(i), f"{next(stream):016x}"], f"{path}: SplitMix64 {i}")
        normal = normals(2026)
        values = []
        for i in range(100000):
            tag, seq, raw = next(rows)
            z = float(raw)
            require(tag == "N" and int(seq) == i and abs(z) <= 3 and abs(z-next(normal)) <= LIMITS["normal"],
                    f"{path}: normal {i}")
            values.append(z)
            yield "normal", z
        mean, variance = statistics.fmean(values), statistics.pvariance(values)
        lag = statistics.fmean(x*y for x, y in zip(values, values[1:]))
        require(abs(mean) <= .012 and abs(variance-.973337) <= .015 and abs(lag) <= .012
                and max(map(abs, values)) >= 2.97, f"{path}: distribution")
        report.update(integers=1024, normal_count=len(values), mean=mean, variance=variance,
                      lag_product=lag, minimum=min(values), maximum=max(values), cases={})
        reference = []
        for key, lie, shot, power, aim, variation, seed, n in cases():
            header = next(rows)
            start = (0, 7, 10)[LIES.index(lie)]
            require(header == ["C", key, lie, shot, f"{power:g}", str(aim), variation, str(seed), str(n),
                               "v0.4-l0-1", "splitmix64-polar-trunc3-v1", "surface-l0-v1", str(start), "2"],
                    f"{path}: header {header}")
            counts, surfaces, cells = Counter(), Counter(), Counter()
            distances, carries, totals = [], [], []
            for i in range(n):
                row = next(rows)
                where = f"{path.name}/{key}/{i}"
                require(len(row) == 25 and row[:2] == ["T", str(i)], where + " row")
                if key == "Standard.Fairway.Pitch":
                    reference.append(row)
                elif key in ("repeat", "prefix"):
                    require(reference[i] == row, where + " repeat or prefix")
                elif key == "otherSeed":
                    require(reference[i][5:8] != row[5:8], where + " seed change")
                status, contact, final = row[2:5]
                require(status in ("Stopped", "OutsideTerrain", "Failed") and contact in (*SURFACES, "")
                        and final in (*SURFACES, ""), where + " labels")
                counts[status] += 1
                v = tuple(float(x) if x else None for x in row[5:])
                require(all(x is not None and math.isfinite(x) for x in v[:13]), where + " initial")
                require(v[0] >= 0 and 0 <= v[1] <= math.pi/2 and v[3:7] == (0, start, .021335, 2)
                        and abs(v[0]-math.hypot(*v[7:10])) < 1e-10, where + " launch")
                if status == "Failed":
                    require(key == "failure" and not contact and not final and all(x is None for x in v[13:]),
                            where + " unexpected failure")
                else:
                    require(all(x is not None and math.isfinite(x) for x in v[13:]), where + " endpoint")
                    x, y, z = v[16:19]
                    require(abs(math.hypot(x-start, z-2)-v[15]) < 1e-10 and y == .021335, where + " displacement")
                    if status == "Stopped":
                        require(final and -15 <= x <= 15 and -5 <= z <= 35, where + " in range")
                        surfaces[final] += 1
                        distances.append(math.hypot(x, z-20))
                        carries.append(v[13])
                        totals.append(v[15])
                        cells[math.floor(x*4), math.floor(z*4)] += 1
                yield where, row[2:5], v

            a, b, c = (counts[t] for t in ("Stopped", "OutsideTerrain", "Failed"))
            require(a+b+c == n and sum(surfaces.values()) == sum(cells.values()) == a, key)
            if key.startswith("Standard.") or key in ("zero", "fixed", "sticking", "stickingBare"):
                require(a == n, key)
            if key.startswith("Wide."):
                expected = (0, 6, 53, 4, 0, 68, 337, 93, 290, 2911, 3615, 2719)
                require(c == 0 and b == expected[4*LIES.index(lie)+SHOTS.index(shot)], key)
            if key in ("partial", "outside", "failure"):
                require((a, b, c) == {"partial": (106, 894, 0), "outside": (0, 100, 0),
                                       "failure": (0, 0, 5)}[key], key)
            stats = [n, a, b, c, b/n, c/n]
            for surface in SURFACES:
                stats.extend([surfaces[surface], surfaces[surface]/n])
            stats += [statistics.fmean(distances), statistics.median(distances),
                      statistics.fmean(carries), statistics.pstdev(carries),
                      statistics.fmean(totals), statistics.pstdev(totals)] if a else [None]*6
            summary = next(rows)
            require(len(summary) == 21 and summary[0] == "S", key + " summary")
            for col, (want, got) in enumerate(zip(stats, summary[1:])):
                if want is None:
                    require(got == "", key + " null")
                else:
                    error = abs(float(got)-want)
                    require(error <= (0 if col < 14 else 1e-10), f"{key} statistic {col} {error}")
                    report["max_recount_error"] = max(report.get("max_recount_error", 0), error)
            report["cases"][key] = dict(stats=stats, cells=len(cells), peak=max(cells.values(), default=0))
            yield key, summary[1:15], stats[14:]
        require(next(rows, None) is None, "extra rows")


def compare(paths):
    reports = [{} for _ in paths]
    pairs = {(i, j): {k: 0 for k in LIMITS} for i, j in itertools.combinations(range(len(paths)), 2)}
    trials = 0
    for group in itertools.zip_longest(*(audit(p, r) for p, r in zip(paths, reports))):
        require(None not in group, "incomplete stream")
        location = group[0][0]
        if "/" in location:
            trials += 1
        for (i, j), errors in pairs.items():
            if location == "normal":
                delta = {"normal": abs(group[i][1]-group[j][1])}
            else:
                require(group[i][1] == group[j][1], f"{location} {paths[i]} vs {paths[j]} labels or counts")
                a, b = group[i][2], group[j][2]
                if len(a) == 6:
                    delta = {"statistic": max((abs(x-y) for x, y in zip(a, b) if x is not None), default=0)}
                else:
                    delta = dict(velocity=max(abs(a[0]-b[0]), math.dist(a[7:10], b[7:10])),
                                 angle=max(abs(a[1]-b[1]), abs(a[2]-b[2])),
                                 time=abs(a[3]-b[3]), spin=math.dist(a[10:13], b[10:13]),
                                 position=math.dist(a[4:7], b[4:7]))
                    if a[13] is not None:
                        delta.update(displacement=max(abs(x-y) for x, y in zip(a[13:16], b[13:16])),
                                     position=max(delta["position"], math.dist(a[16:19], b[16:19])),
                                     time=max(delta["time"], abs(a[19]-b[19])))
            for metric, error in delta.items():
                require(error <= LIMITS[metric], f"{location} {i}/{j} {metric} {error}")
                errors[metric] = max(errors[metric], error)
    require(trials == 84805, "incomplete trial set")
    return dict(trials_per_platform=trials, platforms={p.name: r for p, r in zip(paths, reports)},
                max_error={f"{paths[i].name}/{paths[j].name}": v for (i, j), v in pairs.items()})


if __name__ == "__main__":
    if len(sys.argv) not in (3, 4):
        sys.exit("Usage: python compare_probability.py net.csv editor.csv [android.csv]")
    print(json.dumps(compare([Path(name) for name in sys.argv[1:]]), indent=2))
