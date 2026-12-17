namespace Reports.Application.Features.StockUploads.Queries.GetStockUpload;

public sealed class GetStockUploadValidator : AbstractValidator<GetStockUploadQuery>
{
    public GetStockUploadValidator() =>
        RuleFor(x => x.Id).NotEmpty().WithMessage("Вкажіть завантаження.");
}
