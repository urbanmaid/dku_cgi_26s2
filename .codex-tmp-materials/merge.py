import bpy, json, re, hashlib, os, shutil
ROOT=os.path.dirname(__file__)
SKIP={'rna_type','name','name_full','users','use_fake_user','use_extra_user','is_updated','is_updated_data','is_evaluated','original','session_uid','tag','node_tree','preview','location','width','height','dimensions','select','label','show_options','show_preview','show_texture','hide','parent','inputs','outputs','internal_links'}
def props(x):
    out={}
    for p in x.bl_rna.properties:
        k=p.identifier
        if k in SKIP or p.type=='COLLECTION': continue
        v=getattr(x,k)
        if p.type=='POINTER':
            if isinstance(v,bpy.types.Image) and v.source=='FILE' and not v.packed_file and not v.is_dirty:
                out[k]=[os.path.normcase(os.path.normpath(bpy.path.abspath(v.filepath))),v.source,v.colorspace_settings.name,v.alpha_mode,v.use_view_as_render,list(v.size)]
            else:
                out[k]=v.name_full if isinstance(v,bpy.types.ID) else None
        elif getattr(p,'is_array',False): out[k]=list(v)
        elif isinstance(v,set): out[k]=sorted(v)
        else: out[k]=v
    return out
def fingerprint(m):
    d={'props':props(m),'custom':{k:v.to_dict() if hasattr(v,'to_dict') else v for k,v in m.items()}}
    if m.node_tree:
        nt=m.node_tree
        d['nodes']=[{'name':n.name,'props':props(n),'inputs':[props(s) for s in n.inputs],'outputs':[props(s) for s in n.outputs]} for n in sorted(nt.nodes,key=lambda n:n.name)]
        d['links']=sorted((l.from_node.name,l.from_socket.identifier,l.to_node.name,l.to_socket.identifier) for l in nt.links)
    return hashlib.sha256(json.dumps(d,sort_keys=True,default=str).encode()).hexdigest()
def state():
    d=[]
    for o in sorted(bpy.data.objects,key=lambda o:o.name):
        item=[o.name,o.type,[list(row) for row in o.matrix_world], [fingerprint(s.material) if s.material else None for s in o.material_slots]]
        if o.type=='MESH': item += [[list(v.co) for v in o.data.vertices],[(list(p.vertices),p.material_index) for p in o.data.polygons]]
        d.append(item)
    return hashlib.sha256(json.dumps(d,sort_keys=True).encode()).hexdigest()
report_path=os.path.join(ROOT,'report.json')
if os.environ.get('VERIFY_MATERIALS')=='1':
    report=json.load(open(report_path))
    assert state()==report['state'], 'Object, mesh or material appearance changed'
    assert len(bpy.data.materials)==report['after']
    assert len({fingerprint(m) for m in bpy.data.materials})==len(bpy.data.materials)
    print('VERIFIED',json.dumps(report))
else:
    source=bpy.data.filepath
    backup=os.path.join(ROOT,os.path.basename(source)+'.original')
    if not os.path.exists(backup): shutil.copy2(source,backup)
    before=state()
    groups={}
    for m in bpy.data.materials:
        assert not m.animation_data and not (m.node_tree and m.node_tree.animation_data), 'Animated material needs separate handling'
        groups.setdefault(fingerprint(m),[]).append(m)
    report={'before':len(bpy.data.materials),'merged':{},'state':before,'backup':backup}
    for mats in groups.values():
        mats.sort(key=lambda m:(bool(re.search(r'\.\d+$',m.name)),len(m.name),m.name))
        keep=mats[0]
        for m in mats[1:]:
            report['merged'][m.name]=keep.name
            m.user_remap(keep)
            bpy.data.materials.remove(m)
    assert state()==before
    report['after']=len(bpy.data.materials)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=source)
    with open(report_path,'w') as f: json.dump(report,f,indent=2)
    print('RESULT',report['before'],report['after'])
