"""Bake the sample in a new, disposable Unity editor project."""
import argparse
from pathlib import Path
import shutil
import subprocess
import sys

import water

HERE = Path(__file__).resolve().parent


def bake(editor, project, sdk):
    survey = sdk / "unity/Editor/WaterSurvey.cs"
    footing = sdk / "unity/Shared/WaterLanding.cs"
    fixtures = sdk / "unity/Shared/WaterFixtures.cs"
    textures = sdk / "unity/Editor/WaterTextures.cs"
    helpers = (survey, footing, fixtures, textures)
    for helper in helpers:
        if not helper.is_file():
            raise FileNotFoundError(helper)
    # Only a new project can be used. No import into an artist's existing project.
    if not editor.is_file():
        raise FileNotFoundError(editor)
    project.mkdir(parents=True, exist_ok=False)
    assets, build = project/'Assets', project/'Build'
    (assets/'Editor').mkdir(parents=True)
    (assets/'Qingyu').mkdir()
    (project/'ProjectSettings').mkdir()
    (project/'Packages').mkdir()
    build.mkdir()
    shutil.copyfile(HERE/'unity-modules.json', project/'Packages/manifest.json')
    (project/'ProjectSettings/ProjectVersion.txt').write_text(
        'm_EditorVersion: 2022.3.62f3c1\n', encoding='utf-8')
    for helper in helpers:
        shutil.copyfile(helper, assets/'Editor'/helper.name)
    for name in (HERE/'Editor').glob('Qingyu*.cs'):
        shutil.copyfile(name, assets/'Editor'/name.name)
    for name in HERE.glob('Qingyu*.shader'):
        shutil.copyfile(name, assets/'Qingyu'/name.name)
    shutil.copytree(HERE/'Biome', assets/'Biome')
    (build/'water.json').write_bytes(water.geometry().encode('utf-8'))
    (build/'fish.json').write_bytes(water.art().encode('utf-8'))
    log = project/'editor.log'
    command = [str(editor), '-batchmode', '-force-d3d11', '-quit', '-projectPath',
               str(project), '-executeMethod', 'QingyuArt.Build', '-logFile', str(log)]
    for n in range(2):
        run = subprocess.run(command, cwd=project, check=False)
        report = log.read_text('utf-8-sig', errors='replace') if log.exists() else ''
        if n == 0 and 'Reopen the art project in Linear colour space' in report:
            # Switching an existing graphics backend can require an editor restart.
            continue
        if run.returncode or not all(s in report for s in ('WALK_OK', 'CANOPY_OK', 'QINGYU_OK',
                                                          'QINGYU_COLOUR Linear')):
            raise RuntimeError(f'Unity 构建未通过，请查看 {log}')
        break
    subprocess.run([sys.executable, '-B', str(HERE/'pack.py'), str(build)], check=True)
    gallery = HERE/'gallery'
    gallery.mkdir(exist_ok=True)
    for path in (project/'Preview').glob('*.png'):
        shutil.copyfile(path, gallery/path.name)
    print('预览：', gallery)
    print('构建日志：', log)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('editor', type=Path, help='Unity 2022.3.62f3c1 的 Unity.exe')
    cli.add_argument('project', type=Path, help='用于烘焙的全新工作目录')
    cli.add_argument('--sdk', required=True, type=Path, help='OFCM 源码内的 sdk 目录，仅构建时需要')
    args = cli.parse_args()
    bake(args.editor.resolve(), args.project.resolve(), args.sdk.resolve())
