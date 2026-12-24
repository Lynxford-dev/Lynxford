using Mediator;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// A stream runs past the steps of the pipeline.
internal sealed record AllOrders : IStreamQuery<int>;
