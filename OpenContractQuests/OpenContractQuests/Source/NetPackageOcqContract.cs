using System.IO;

namespace OCQ
{
    /// <summary>Client -> server: the player picked a wheel option on a contract.</summary>
    public class NetPackageOcqContractRequest : NetPackage
    {
        ContractMode mode;
        ContractKind kind;
        ContractType type;

        public override NetPackageDirection PackageDirection => NetPackageDirection.ToServer;

        public NetPackageOcqContractRequest Setup(ContractMode _mode, ContractKind _kind, ContractType _type)
        {
            mode = _mode;
            kind = _kind;
            type = _type;
            return this;
        }

        public override void read(PooledBinaryReader _reader)
        {
            mode = (ContractMode)_reader.ReadByte();
            kind = (ContractKind)_reader.ReadByte();
            type = (ContractType)_reader.ReadByte();
        }

        public override void write(PooledBinaryWriter _writer)
        {
            base.write(_writer);
            BinaryWriter w = _writer;
            w.Write((byte)mode);
            w.Write((byte)kind);
            w.Write((byte)type);
        }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            if (_world == null || Sender == null) return;
            if (!(_world.GetEntity(Sender.entityId) is EntityPlayer player)) return;
            EligibilityInfo info = ContractUse.Evaluate(player, mode, kind, type);
            SingletonMonoBehaviour<ConnectionManager>.Instance.SendPackage(
                NetPackageManager.GetPackage<NetPackageOcqContractResult>().Setup(mode, kind, type, info),
                _onlyClientsAttachedToAnEntity: false, player.entityId);
        }
    }

    /// <summary>Server -> client: the result, shown to the player.</summary>
    public class NetPackageOcqContractResult : NetPackage
    {
        ContractMode mode;
        ContractKind kind;
        ContractType type;
        EligibilityInfo info;

        public override NetPackageDirection PackageDirection => NetPackageDirection.ToClient;

        public NetPackageOcqContractResult Setup(ContractMode _mode, ContractKind _kind, ContractType _type, EligibilityInfo _info)
        {
            mode = _mode;
            kind = _kind;
            type = _type;
            info = _info;
            return this;
        }

        public override void read(PooledBinaryReader _reader)
        {
            mode = (ContractMode)_reader.ReadByte();
            kind = (ContractKind)_reader.ReadByte();
            type = (ContractType)_reader.ReadByte();
            info.Result = (EligibilityResult)_reader.ReadByte();
            info.PoiName = _reader.ReadString();
            info.PoiTier = _reader.ReadInt32();
            info.MissionTier = _reader.ReadInt32();
            info.PoiPos = StreamUtils.ReadVector3i(_reader);
            info.PoiSize = StreamUtils.ReadVector3i(_reader);
            info.LockedUntil = _reader.ReadUInt64();
            if (info.PoiName.Length == 0) info.PoiName = null;
        }

        public override void write(PooledBinaryWriter _writer)
        {
            base.write(_writer);
            BinaryWriter w = _writer;
            w.Write((byte)mode);
            w.Write((byte)kind);
            w.Write((byte)type);
            w.Write((byte)info.Result);
            w.Write(info.PoiName ?? "");
            w.Write(info.PoiTier);
            w.Write(info.MissionTier);
            StreamUtils.Write(_writer, info.PoiPos);
            StreamUtils.Write(_writer, info.PoiSize);
            w.Write(info.LockedUntil);
        }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            ContractUse.Show(_world?.GetPrimaryPlayer(), mode, kind, type, info);
        }
    }
}
