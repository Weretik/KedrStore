namespace Reports.Application.Features.SalesUploads.Queries.GetSalesUpload;

public sealed class GetSalesUploadValidator : AbstractValidator<GetSalesUploadQuery>
{
    public GetSalesUploadValidator() =>
        RuleFor(x => x.Id).NotEmpty().WithMessage("Вкажіть завантаження.");
}
