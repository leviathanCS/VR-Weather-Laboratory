# Offline only. Run from a directory containing city.zip extracted to shapes/ and square.osm.
# python -m pip install pyproj pyshp mapbox-earcut numpy
from pathlib import Path
import struct
import numpy as np
from mapbox_earcut import triangulate_float64
import glob,shapefile as shp,xml.etree.ElementTree as ET,pyproj,math,collections
osm=ET.parse("square.osm")
trans=pyproj.Transformer.from_crs(4326,5514)
def pt(e):
 x,z=trans.transform(float(e.get("lat")),float(e.get("lon")))
 return complex(x+822420,z+1069694)
nodes={e.get("id"):pt(e) for e in osm.findall("node")}
ways=[({t.get("k"):t.get("v") for t in w.findall("tag")},[nodes[n.get("ref")] for n in w.findall("nd")]) for w in osm.findall("way")]
import cmath
rot=cmath.exp(0.285j)
def local(p):return p*rot

out=Path(__file__).resolve().parents[1]/'Assets/WeatherLab/Station/Resources'
# Camera over the southern frontage. Units remain metres throughout.
def world(p): return local(p)-complex(35,-133)
def pathline(l):
 return ';'.join(f'{world(v).real:.3f},{world(v).imag:.3f}' for v in l)
tracks=[l for t,l in ways if t.get('railway')=='tram' and any(abs(p)<150 for p in l)]
tracks.sort(key=lambda l:sum(local(p).imag for p in l)/len(l))
roads=[]
for t,l in ways:
 if t.get('name')=='náměstí Republiky' and t.get('highway') and max(local(p).real for p in l)>70 and min(local(p).imag for p in l)<52:
  roads.append(l)
def extension(name,endpoint,at_start):
 for t,l in ways:
  if t.get('name')==name and l[-1 if at_start else 0]==endpoint:
   return l
 raise ValueError('Missing street connection: '+name)
approach=extension('Františkánská',roads[0][0],True)
exitroad=extension('Rooseveltova',roads[7][-1],False)
roads.extend([extension('Františkánská',approach[0],True),approach,exitroad,extension('Rooseveltova',exitroad[-1],False)])
print('rails',len(tracks),'roads',len(roads))
for l in roads:print(pathline([l[0],l[-1]]))
(out/'CityRoutes.csv').write_text('\n'.join(pathline(l) for l in tracks+roads))
colors=[0xead8b8,0xebc2a8,0xc0d2c7,0xf5e2c9,0xd4ac7a,0xd4d8da,0xe5b38c,0xf3cb90,0xe4c3b0]
roofs=[0x985140,0x964934,0x864532,0x615f5d,0xb05d43,0x7d4238]
triangles=bytearray()
stats=collections.Counter()
landmarks=[]
for fn in glob.glob('shapes/**/*Plochy.shp',recursive=True):
 if 'objekty' in fn:continue
 a=shp.Reader(fn)
 for rec in a.iterShapeRecords(bbox=(-822697,-1069880,-822110,-1069380)):
  s=rec.shape
  layer,bid=rec.record[:2]
  if not bid or layer=='Zakladova_deska':continue
  p=world(complex(s.points[0][0]+822420,s.points[0][1]+1069694))
  if p.imag < -18 or abs(p.real)>233 or p.imag>357:continue
  church=bid.endswith('100681')
  if not church and (p.imag>242 or abs(p.real)>140) and layer.startswith(('Vikyr','Komin','Nadstavba')):continue
  seed=int(bid[-6:])
  roof='stresni' in layer or (church and min(s.z)>366)
  color=(0x41605f if roof else 0xc3ac8b) if church else (roofs[seed%6] if roof else colors[seed%9])
  points=[world(complex(x+822420,z+1069694)) for x,z in s.points]
  v=np.array([(p.real,h-312.1,p.imag) for p,h in zip(points,s.z)],dtype=float)
  if church:landmarks.append(v)
  # Project onto the dominant plane. Horizontal triangulation loses vertical facades.
  ends=np.array([*s.parts[1:],len(v)],dtype='uint32')
  ring=v[:ends[0]]-v[0]
  normal=np.cross(ring[:-1],ring[1:]).sum(axis=0)
  if np.linalg.norm(normal)<.00001:continue
  indices=triangulate_float64(np.delete(v,abs(normal).argmax(),axis=1),ends)
  for tri in v[indices].reshape(-1,3,3):
   triangles.extend(struct.pack('<I9f',color|((8 if roof else 3)<<24),*tri.flatten()))
  stats[bid]+=len(indices)//3
  # Decorative window rows, only on sizable street walls. Not surveyed openings.
  if layer!='Svisle_obvodove_steny' or abs(p.real)>135 or p.imag>247:continue
  a,b=max(zip(v[:-1],v[1:]),key=lambda pair:np.linalg.norm((pair[1]-pair[0])[[0,2]]))
  tangent=b-a
  tangent[1]=0
  length=np.linalg.norm(tangent)
  low,high=v[:,1].min(),v[:,1].max()
  if length<3 or high-low<5:continue
  # Skip sloping gables and attic walls. Keep the highest window below both eaves.
  if low>4 and not church:continue
  top=v[v[:,1]>low+3.4,1]
  if not len(top):continue
  high=top.min()
  if high-low<4.2 or (church and (low>4 or high-low<12)):continue
  tangent/=length
  normal=np.cross(tangent,[0,1,0])
  if normal.dot(np.array([-12,0,103])-a)<0:normal=-normal
  cols=max(1,round(length/(4.8 if church else 3.18)))
  rows=1 if church else max(1,round((high-low)/3.96))
  def quad(c,verts):
   for j in (1,2):triangles.extend(struct.pack('<I9f',c|(3<<24),*verts[0],*verts[j],*verts[j+1]))
  def trim(c,center,half,h):
   quad(c,[center+tangent*x+[0,y,0] for x,y in [(-half,-h),(-half,h),(half,h),(half,-h)]])
  if not church and p.imag<215 and abs(p.real)<107:
   for y,h,c in [(high-.38,.14,0xffedce),(high-.61,.07,0x92745e),(low+3.85,.13,0xfff0da),(low+.42,.36,0x927b68)]:
    center=a+tangent*length*.5+normal*.145
    center[1]=y
    trim(c,center,length*.5,h)
  for col in range(cols):
   for row in range(rows):
    center=a+tangent*length*(col+.5)/cols+normal*.105
    center[1]=low+(high-low)*(row+.52)/rows
    if center[1]<.3:continue
    for extra,offset,c in [(.15,0,0xf0dfc0 if not church else 0x85745b),(0,.035,0x2d4556 if not church else 0x20323b)]:
     half=(.61 if not church else 1.0)+extra
     h=min((high-low)/rows*.29,6 if church else 1.14)+extra
     verts=[center+tangent*x+normal*offset+[0,y,0] for x,y in [(-half,-h),(-half,h),(half,h),(half,-h)]]
     if church:verts.insert(2,center+normal*offset+[0,h+.9,0])
     if not extra and p.imag<215 and abs(p.real)<107:
      line=center+normal*.19
      trim(0x736359 if church else 0xd8cabb,line,.058,h)
      trim(0x6a5849 if church else 0xe7d9bb,line+[0,.34,0],half,.058)
      if church:
       trim(0x837363,line+[0,2.4,0],half,.07)
       trim(0xa6947b,line+tangent*1.6,.19,h+1.9)
      else:
       trim(0x907c66,line-[0,h+.25,0],half+.28,.08)
     for j in range(1,len(verts)-1):
      triangles.extend(struct.pack('<I9f',c|((3 if extra or church else 4)<<24),*verts[0],*verts[j],*verts[j+1]))
landmark=np.concatenate(landmarks)
print(len(stats),sum(stats.values()),len(triangles)//40,landmark.min(axis=0),landmark.max(axis=0))
assert len(tracks)==2 and len(stats)>50 and landmark[:,1].max()>100
(out/'CityShells.bytes').write_bytes(triangles)
