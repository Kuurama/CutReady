namespace CutReady;

public class CutReadyConfig
{
    public virtual bool FirstCutWarmup { get; set; } = true;
    public virtual bool AdaptivePools { get; set; } = true;
    public virtual bool GcAtRest { get; set; } = true;
    public virtual int GcGrowthMiB { get; set; }
}
