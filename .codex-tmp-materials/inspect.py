import bpy, json
for m in bpy.data.materials:
    print('MAT', json.dumps({'name':m.name,'users':m.users,'nodes':[(n.name,n.bl_idname,[(i.name,str(i.default_value[:]) if hasattr(i.default_value,'__len__') and not isinstance(i.default_value,str) else str(i.default_value)) for i in n.inputs if hasattr(i,'default_value')], getattr(getattr(n,'image',None),'name',None)) for n in m.node_tree.nodes] if m.node_tree else None}))
print('TOTAL',len(bpy.data.materials))
