"""Independent check, run with Python + trimesh + numpy."""
from pathlib import Path
import json,wave,struct,trimesh,numpy as np
root=Path(__file__).resolve().parents[1]
js=(root/'preview/data.js').read_text(encoding="utf-8")
data=json.loads(js[13:js.index(';\n')])
report=['独立读取检查 · trimesh '+trimesh.__version__+' 与 Python wave','模型数值按宽 × 高 × 深记录，单位为米。此报告未验证 Unity 中的导入、渲染、碰撞或手感。','']
assert len(data)==6
for d in data:
    obj=root/'kit/models'/(d['id']+'.obj')
    scene=trimesh.load_scene(obj,process=False)
    groups=scene.geometry.values()
    tris=sum(len(g.faces) for g in groups)
    assert tris==len(d['f'])
    assert np.allclose(scene.extents,d['size'],atol=.0006)
    assert min(min(g.area_faces) for g in groups)>1e-12
    mats={g.visual.material.name for g in groups}
    assert mats=={t[0] for t in d['f']},(mats,d['id'])
    assert all(g.volume>0 for g in groups)
    report.append(d['id']+'　'+' × '.join('%.3f'%n for n in scene.extents)+'　%d 三角面　%d 种材质'%(tris,len(mats)))
report.append('')
clips=sorted((root/'kit/sfx').glob('*.wav'))
assert len(clips)==5
for path in clips:
    with wave.open(str(path),'rb') as f:
        n=f.getnframes()
        assert f.getframerate()==48000 and f.getsampwidth()==2 and f.getnchannels()==1
        samples=struct.unpack('<%dh'%n,f.readframes(n))
        peak=max(map(abs,samples))
        assert 14000<peak<30000 and samples[0]==samples[-1]==0
        report.append(path.stem+'　%.2f 秒　48 kHz / 16 位 / 单声道　峰值 %d'%(n/48000,peak))
report.append('\n6 个 OBJ、6 个 MTL、5 个 WAV 均已读入并通过上述检查。')
(root/'kit/素材检查.txt').write_text('\n'.join(report),encoding='utf-8-sig')
print('\n'.join(report))
