using UnityEngine;

namespace OCQ
{
    /// <summary>Client -> server: a quest reported a POI event (see PoiEvents).</summary>
    public class NetPackageOcqPoiEvent : NetPackage
    {
        PoiEventKind kind;
        Vector3 pos;

        public override NetPackageDirection PackageDirection => NetPackageDirection.ToServer;

        public NetPackageOcqPoiEvent Setup(PoiEventKind _kind, Vector3 _pos)
        {
            kind = _kind;
            pos = _pos;
            return this;
        }

        public override void read(PooledBinaryReader _reader)
        {
            kind = (PoiEventKind)_reader.ReadByte();
            pos = StreamUtils.ReadVector3(_reader);
        }

        public override void write(PooledBinaryWriter _writer)
        {
            base.write(_writer);
            ((System.IO.BinaryWriter)_writer).Write((byte)kind);
            StreamUtils.Write(_writer, pos);
        }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            if (_world == null || Sender == null) return;
            EntityPlayer reporter = _world.GetEntity(Sender.entityId) as EntityPlayer;
            PoiEvents.Apply(kind, pos, reporter);
        }
    }
}
