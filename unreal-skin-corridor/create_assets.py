"""Run with UnrealEditor-Cmd -run=pythonscript -script=<this file>."""
from pathlib import Path
import unreal as u

root = Path(u.Paths.project_dir()).resolve()
lib = u.MaterialEditingLibrary
tools = u.AssetToolsHelpers.get_asset_tools()
material = u.load_asset('/Game/M_Corridor')
if not material:
    material = tools.create_asset('M_Corridor', '/Game', u.Material, u.MaterialFactoryNew())
lib.delete_all_material_expressions(material)
material.set_editor_property('two_sided', True)
material.set_editor_property('tangent_space_normal', False)

def node(cls, x=0, y=0):
    return lib.create_material_expression(material, cls, x, y)

def scalar(name, value, y):
    n = node(u.MaterialExpressionScalarParameter, -1000, y)
    n.set_editor_property('parameter_name', name)
    n.set_editor_property('default_value', value)
    return n

width = scalar('Width', 4, 0)
density = scalar('Density', 1, 100)
lift = scalar('Lift', .8, 200)
geometry = scalar('Geometry', 1, 300)
roughness = scalar('Roughness', .55, 400)
hero = node(u.MaterialExpressionVectorParameter, -1000, 500)
hero.set_editor_property('parameter_name', 'Hero')
hero.set_editor_property('default_value', u.LinearColor(-6.033333, -.234375, 0, 0))
position = node(u.MaterialExpressionWorldPosition, -1000, -200)
normal = node(u.MaterialExpressionVertexNormalWS, -1000, -100)

shared = (root.parent / 'skin-corridor-shared' / 'Flakes.hlsl').read_text()
# Custom expressions permit helper functions as struct methods.
functions = 'struct Flakes {\n' + shared + '''
float h(float2 p,float width,float density,float lift,float2 hero){
 float f=flakeHeight(p,width,density,lift);
 float2 q=(p-hero)/(width*float2(.7,.55));
 if(dot(q,q)<1) f=max(f,lift*(.3+3*pow((q.x*.875+1)*.5,4)));
 return f;
}
}; Flakes flakes;
'''
custom = node(u.MaterialExpressionCustom, -450, 0)
custom.set_editor_property('description', 'Shared flakes: macro normal in A; micro normal in both')
custom.set_editor_property('output_type', u.CustomMaterialOutputType.CMOT_FLOAT3)
names = ['Position', 'Normal', 'Width', 'Density', 'Lift', 'Geometry', 'Hero']
inputs = []
for name in names:
    item = u.CustomInput()
    item.set_editor_property('input_name', name)
    inputs.append(item)
custom.set_editor_property('inputs', inputs)
custom.set_editor_property('code', functions + '''
float2 p=Position.yx*.01;
float3 n=normalize(Normal);
float e=.012*Width;
if(Geometry<.5){
 float dx=(flakes.h(p+float2(e,0),Width,Density,Lift,Hero.xy)-flakes.h(p-float2(e,0),Width,Density,Lift,Hero.xy))/(2*e);
 float dz=(flakes.h(p+float2(0,e),Width,Density,Lift,Hero.xy)-flakes.h(p-float2(0,e),Width,Density,Lift,Hero.xy))/(2*e);
 n=normalize(n+float3(-dz,-dx,0)*abs(n.z));
}
float fine=flakes.flakeNoise(p*20,80)+.5*flakes.flakeNoise(p*40,160)+.25*flakes.flakeNoise(p*80,320);
float attenuation=1-smoothstep(.2,1,max(length(ddx(p*30)),length(ddy(p*30))));
float3 dpdx=ddx(Position*.01),dpdy=ddy(Position*.01),r1=cross(dpdy,n),r2=cross(n,dpdx);float det=dot(dpdx,r1);
return normalize(abs(det)*n-sign(det)*(ddx(fine)*r1+ddy(fine)*r2)*.006*attenuation);
''')
for name, value in zip(names, [position, normal, width, density, lift, geometry, hero]):
    lib.connect_material_expressions(value, '', custom, name)
lib.connect_material_property(custom, '', u.MaterialProperty.MP_NORMAL)
lib.connect_material_property(roughness, '', u.MaterialProperty.MP_ROUGHNESS)

color = node(u.MaterialExpressionCustom, -450, -300)
color.set_editor_property('description', 'Shared deterministic skin color variation')
color.set_editor_property('output_type', u.CustomMaterialOutputType.CMOT_FLOAT3)
ci = []
for name in ['Position', 'Width']:
    item = u.CustomInput(); item.set_editor_property('input_name', name); ci.append(item)
color.set_editor_property('inputs', ci)
color.set_editor_property('code', functions + '''
float grain=flakes.flakeNoise(Position.yx*.01/max(.25,Width),64);
return lerp(float3(.29,.105,.055),float3(.75,.43,.26),grain*.5+.35);
''')
lib.connect_material_expressions(position, '', color, 'Position')
lib.connect_material_expressions(width, '', color, 'Width')
lib.connect_material_property(color, '', u.MaterialProperty.MP_BASE_COLOR)
# A little ambient fill in the otherwise dark reference room.
ambient = node(u.MaterialExpressionMultiply, 0, -200)
ambient.set_editor_property('const_b', .15)
lib.connect_material_expressions(color, '', ambient, 'A')
lib.connect_material_property(ambient, '', u.MaterialProperty.MP_EMISSIVE_COLOR)
lib.recompile_material(material)
assert u.EditorAssetLibrary.save_loaded_asset(material), 'Could not save corridor material'

levels = u.get_editor_subsystem(u.LevelEditorSubsystem)
if not u.EditorAssetLibrary.does_asset_exist('/Game/Corridor'):
    assert levels.new_level('/Game/Corridor'), 'Could not create corridor level'
    assert levels.save_current_level(), 'Could not save corridor level'
u.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
u.log('CORRIDOR_ASSETS_CREATED')
