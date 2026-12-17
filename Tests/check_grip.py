"""Offline geometry regression test for the range and shore. Requires NumPy and SciPy.

All positions in mm, in the weapon's local frame (+z toward the muzzle).
The receiver and pump include the imported triangles, not decorative hardware.
Camera and inspection rotations act on both meshes and preserve intersection.
"""
from pathlib import Path
import numpy as np
from scipy.spatial.transform import Rotation

DATA = Path(__file__).resolve().parents[1] / 'Assets/StreamingAssets/Range'

def mesh(name, folder=DATA):
    raw = np.fromfile(folder / (name + '.bin'), '<f4').reshape(-1, 3, 10)
    assert np.isfinite(raw).all()
    return raw[:, :, :3].astype(float) * 1000

def check(hand, weapon, label):
    """Cull by bounds, then test face normals and all edge cross products."""
    lo, hi = hand.min(1), hand.max(1)
    for tri in weapon:
        ids = np.flatnonzero(((lo < tri.max(0)+1e-6) & (hi > tri.min(0)-1e-6)).all(axis=1))
        if not len(ids):
            continue
        candidates = hand[ids]
        a = np.roll(candidates, 1, 1) - candidates
        b = np.roll(tri, 1, 0) - tri
        axes = np.concatenate((
            np.cross(a[:,0], a[:,1])[:,None,:],
            np.broadcast_to(np.cross(b[0], b[1]), (len(ids),1,3)),
            np.cross(a[:,:,None], b[None,None]).reshape(len(ids),9,3)
        ), axis=1).transpose(0,2,1)
        p, q = candidates @ axes, tri @ axes
        apart = (p.min(1) > q.max(1)+1e-9) | (q.min(1) > p.max(1)+1e-9)
        hits = ids[~apart.any(1)]
        if len(hits):
            raise AssertionError(f'{label} intersects the weapon at hand face {hits[0]}')

def ease(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1)
    return t*t*(3-2*t)

def check_support_thumb():
    # Longitudinal UV marks the three joints. The centres of the thumb
    # rings stay in a cross-section perpendicular to the barrel (+Z).
    vertices = np.fromfile(DATA / 'support.bin', '<f4').reshape(-1, 10)
    thumb = vertices[vertices[:,5] == 8]
    centres = np.array([thumb[thumb[:,3] == t, :3].mean(0) for t in (1, 2, 3)]) * 1000
    assert np.ptp(centres[:,2]) < .2, 'support thumb bends along the barrel'
    assert (np.diff(centres[:,1]) > 18).all(), 'support thumb folds back'
    assert (np.diff(centres[:,0]) >= 0).all(), 'support thumb bends away from the pump'

def check_palm(slide):
    raw = np.fromfile(DATA / 'support.bin', '<f4').reshape(-1, 10)
    palm = raw[raw[:,5] == 15, :3] * 1000
    underside = slide[:,:,1].min() - 3
    for z in (-24,-8,8,24):
        pad = palm[(abs(palm[:,0]+4)<6) & (abs(palm[:,2]-z)<8)]
        gap = underside - pad[:,1].max()
        assert 0 < gap < .5, f'gap below pump at z={z}: {gap:.3f} mm'

def loading(a, repeat, more):
    # Corresponds to Load and WeaponDraw in OmutWeaponView.cs.
    load = (1 if repeat else ease(.015,.33,a)) * (1 if more else 1-ease(.73,1.035,a))
    up = ease(.104 if repeat else .245,.509,a)*(1-ease(.674,1.019,a))
    press = ease(.506,.646,a)*(1-ease(.674,.78,a))
    carry = np.array([0,-377,83])*(1-up)+np.array([0,-26,-9])*up+[0,4*press,39*np.sin(np.pi*up)+17*press]
    reach = ease(.14,.91,load)
    left = np.array([0,3,234])*(1-reach)+carry*reach-[0,72*np.sin(np.pi*ease(.095,.91,load)**.62),0]
    release, cup = ease(0,.14,load), ease(.46,.91,load)
    if not more and a>.73:
        back = ease(.73,.966,a)
        left = carry*(1-back)+np.array([0,3,234])*back+[0,136*back*(1-back),0]
        cup, release, reach = 1-ease(.78,.905,a), 1-ease(.965,1.032,a), 1-back
    rot = Rotation.from_euler('zxy',np.array([5,-8,0])*reach*(1-up),degrees=True)
    held = (1-press)*loading_hand + press*pushing if cup == 1 else loading_hand
    return ((1-release)*support + (release-cup)*opened + cup*held) @ rot.as_matrix().T + left

def check_knife():
    shore = DATA.parent / 'Shore'
    reach, grasp, knife = (mesh(name, shore) for name in ('reach', 'grasp', 'knife'))
    assert reach.shape == grasp.shape
    # The index is the finger nearest the blade. Its tip must already turn
    # back toward the palm before contact, without bending sideways.
    raw = np.fromfile(shore / 'reach.bin', '<f4').reshape(-1, 10)
    index = raw[(raw[:,5] == 14) & (raw[:,2] > .021)]
    pip, dip, tip = [index[index[:,3] == u, :3].mean(0)*1000 for u in (1, 2, 3)]
    assert pip[1] > dip[1] and tip[1] > dip[1]+5, 'extended index during reach'
    assert abs(tip[2]-pip[2]) < 3, 'sideways index bend'
    # DrawShore switches to handle space at reachIn=.55. X is the bank
    # normal. Sample the sweep over the handle as well as the final grip.
    for t in np.linspace(2.45, 3.23, 53):
        reach_in = ease(1.96, 2.88, t)
        closed = ease(2.77, 3.23, t)
        gap = np.array([0,190,-418])*(1-reach_in)
        gap[0] += 54*np.sin(np.pi*reach_in) + 25*(1-closed)
        hand = (1-closed)*reach + closed*grasp + gap
        check(hand, knife, f'knife grip {t}')
    print('PASS: right hand closing around kitchen knife')

if __name__ == '__main__':
    check_knife()
    check_support_thumb()
    body, slide = mesh('body'), mesh('slide')
    check_palm(slide)
    grip, pull = mesh('grip'), mesh('pull')
    support, opened, loading_hand = mesh('support'), mesh('open'), mesh('feed')
    pushing = mesh('push')
    weapon = np.vstack([body, slide])
    # The shell and hand share a local frame through the approach.
    shell = mesh('shell')
    for t in np.linspace(0,1,51):
        check((1-t)*loading_hand+t*pushing, shell+[0,24*t,32*t], f'shell contact {t}')
    for t in np.linspace(0,1,21):
        check((1-t)*grip+t*pull,weapon,f'trigger {t}')
        delta = [0,0,-92*t]
        check(support+[0,3,234]+delta,np.vstack([body,slide+delta]),f'pump {t}')
    # Fully raised between consecutive shells. Only the first and last
    # shell require transitions. The seated part of each cycle is identical.
    for i in range(208):
        t = i*.005
        check(loading(t,False,False),weapon,f'single shell {t}')
        if t<.33 or t>.73:
            check(loading(t,True,True),weapon,f'repeated shell {t}')
    print('PASS: palm, support thumb, trigger, pump, shell contact, single and repeated loading poses')
