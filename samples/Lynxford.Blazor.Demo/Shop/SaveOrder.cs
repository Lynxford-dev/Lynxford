using FluentValidation;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

/// <summary>A new order (no <see cref="Id"/>), or a change to one. The form fills it in directly.</summary>
public sealed record SaveOrder : IOperation<Result<int>>
{
    public static string Permission => "orders.save";

    public int? Id { get; init; }
    public int Version { get; init; }

    public string? Customer { get; set; }
    public string? Bike { get; set; }
    public string? Phone { get; set; }
    public OrderStatus Status { get; set; }
    public Jobs Jobs { get; set; }
    public int? MechanicId { get; set; }
    public DateOnly? DueDate { get; set; }
    public TimeOnly? DueTime { get; set; }
    public decimal? Price { get; set; }
    public bool Urgent { get; set; }
    public string? Notes { get; set; }

    public static SaveOrder From(RepairOrder o) => new()
    {
        Id = o.Id,
        Version = o.Version,
        Customer = o.Customer,
        Bike = o.Bike,
        Phone = o.Phone,
        Status = o.Status,
        Jobs = o.Jobs,
        MechanicId = o.MechanicId,
        DueDate = o.DueDate,
        DueTime = o.DueTime,
        Price = o.Price,
        Urgent = o.Urgent,
        Notes = o.Notes,
    };

    private RepairOrder WriteTo(RepairOrder o) => o with
    {
        Customer = Customer!,
        Bike = Bike!,
        Phone = Phone,
        Status = Status,
        Jobs = Jobs,
        MechanicId = MechanicId,
        DueDate = DueDate,
        DueTime = DueTime,
        Price = Price,
        Urgent = Urgent,
        Notes = Notes,
    };

    internal sealed class Validator : AbstractValidator<SaveOrder>
    {
        public Validator()
        {
            RuleFor(x => x.Customer).NotEmpty().WithMessage("Whose bike is it?");
            RuleFor(x => x.Bike).NotEmpty().WithMessage("Which bike?");
            RuleFor(x => x.Jobs).NotEqual(Jobs.None).WithMessage("Choose at least one job.");
            RuleFor(x => x.Price).InclusiveBetween(1, 5000).WithMessage("From 1 to 5000.");
            RuleFor(x => x.DueDate).NotNull().WithMessage("When will it be ready?");
            RuleFor(x => x.MechanicId).NotNull().When(x => x.Status != OrderStatus.New).WithMessage("Someone has to be working on it.");
            RuleFor(x => x.Notes).MaximumLength(200).WithMessage("No more than 200 characters.");
        }
    }

    internal sealed class Rules : DataRules<SaveOrder>
    {
        public Rules() => Check(order => order.Customer == "Nobody" ? Failure.Validation("This customer is blocked.", nameof(Customer)) : null);
    }

    internal sealed class Handler(RepairShop shop) : ICommandHandler<SaveOrder, Result<int>>
    {
        public async ValueTask<Result<int>> Handle(SaveOrder command, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            if (command.Id is not { } id)
                return shop.Add(command.WriteTo(new() { Id = 0, Customer = "", Bike = "" }));
            return shop.Update(id, command.Version, command.WriteTo)
                ? id
                : Failure.Conflict("Someone else has changed this order.", FailureCodes.Concurrency);
        }
    }
}
