using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using SportsFieldBooking.DataAccess.Entities;
using SportsFieldBooking.DataAccess.Repositories;

namespace SportsFieldBooking.API.Controllers.OData;

public class FieldsController : ODataController
{
    private readonly IUnitOfWork _uow;
    public FieldsController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<Field> Get() => _uow.Fields.Query();
}

[Authorize]
public class BookingsController : ODataController
{
    private readonly IUnitOfWork _uow;
    public BookingsController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<Booking> Get() => _uow.Bookings.Query();
}

public class FieldPricingRulesController : ODataController
{
    private readonly IUnitOfWork _uow;
    public FieldPricingRulesController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<FieldPricingRule> Get() => _uow.FieldPricingRules.Query();
}

public class GoldenDaysController : ODataController
{
    private readonly IUnitOfWork _uow;
    public GoldenDaysController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<GoldenDay> Get() => _uow.GoldenDays.Query();
}

[Authorize(Roles = "Owner,Admin")]
public class PromotionsController : ODataController
{
    private readonly IUnitOfWork _uow;
    public PromotionsController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<Promotion> Get() => _uow.Promotions.Query();
}

[Authorize]
public class WalletTransactionsController : ODataController
{
    private readonly IUnitOfWork _uow;
    public WalletTransactionsController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<WalletTransaction> Get() => _uow.WalletTransactions.Query();
}

[Authorize]
public class PointTransactionsController : ODataController
{
    private readonly IUnitOfWork _uow;
    public PointTransactionsController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<PointTransaction> Get() => _uow.PointTransactions.Query();
}

[Authorize(Roles = "Owner,Admin")]
public class MaintenanceRequestsController : ODataController
{
    private readonly IUnitOfWork _uow;
    public MaintenanceRequestsController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<MaintenanceRequest> Get() => _uow.MaintenanceRequests.Query();
}

[Authorize(Roles = "Admin,SuperAdmin")]
public class UsersController : ODataController
{
    private readonly IUnitOfWork _uow;
    public UsersController(IUnitOfWork uow) => _uow = uow;

    [EnableQuery]
    public IQueryable<User> Get() => _uow.Users.Query();
}
