"""Package the official Mirror release subset. Requires Python 3.9 or newer."""
import gzip
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import sys
import tarfile

VERSION = '96.11.6'
SHA256 = '8c622bacba2c06e417bf3f28c8247eaed9a0ad824467baaed23eadb06d3c7570'
data = Path(sys.argv[1]).read_bytes()
if hashlib.sha256(data).hexdigest() != SHA256:
    raise SystemExit('Expected the unmodified Mirror-96.11.6.unitypackage release')
files = {}
folders = {'Core','Plugins','CompilerSymbols','Editor/Weaver','Transports/KCP','Transports/Threaded'}
with tarfile.open(fileobj=io.BytesIO(gzip.decompress(data)), mode='r:') as src:
    members = {m.name:m for m in src if m.isfile()}
    for name in members:
        if not name.endswith('/pathname'):
            continue
        path = PurePosixPath(src.extractfile(name).read().decode().strip())
        if path.parts[:2] != ('Assets','Mirror') or '..' in path.parts:
            continue
        rel = path.relative_to('Assets/Mirror').as_posix()
        if rel not in {'LICENSE','version.txt','Editor','Transports','Transports/Mirror.Transports.asmdef'} and not any(
                rel == d or rel.startswith(d+'/') for d in folders):
            continue
        for ext in ('','.meta'):
            key = name[:-8]+'asset'+ext
            if key in members:
                files[rel+ext] = src.extractfile(key).read()

# Local kcp2k 1.41 fix. An unreliable packet cannot start the reliable Hello
# handshake. Creating a peer for a late disconnect fires repeated replies and
# OnDisconnected callbacks for a connection the server already removed.
server = 'Transports/KCP/kcp2k/highlevel/KcpServer.cs'
anchor = b'                // create a new KcpConnection based on last received\r\n'
guard = (
    b'                // Only reliable Hello can open a peer. Late disconnects need no reply.\r\n'
    b'                if (segment.Count > 0 && segment.Array[segment.Offset] == (byte)KcpChannel.Unreliable)\r\n'
    b'                    return;\r\n\r\n'
)
if (hashlib.sha256(files[server]).hexdigest() != 'ce4f0bdd76f41b11c01514ad878143c8f2941395551d7bc2024dfb8944717e4d'
        or files[server].count(anchor) != 1):
    raise SystemExit('Review the KCP server patch against the pinned release')
files[server] = files[server].replace(anchor, guard+anchor)

files['Transports/Mirror.Transports.asmdef'] = b'{"name":"Mirror.Transports","references":["Mirror","kcp2k"]}\n'
files['package.json'] = (json.dumps(dict(name='com.shiosai.mirror',version=VERSION,
    displayName='Mirror • Core, Weaver and KCP',license='MIT'),separators=(',',':'),ensure_ascii=False)+'\n').encode()
files['package.json.meta'] = b'fileFormatVersion: 2\nguid: 24bd89eb448e42138597c2a8dd52fd61\n'
with open(f'Packages/mirror-{VERSION}.tgz','wb') as raw:
    with gzip.GzipFile(filename='',mode='wb',fileobj=raw,mtime=0) as gz, tarfile.open(mode='w:',fileobj=gz) as dest:
        for name, data in sorted(files.items()):
            info = tarfile.TarInfo('package/'+name)
            info.size = len(data)
            dest.addfile(info,io.BytesIO(data))
print(f'Wrote {len(files)} files')
