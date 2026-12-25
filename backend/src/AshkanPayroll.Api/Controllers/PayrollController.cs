using AshkanPayroll.Api;
using AshkanPayroll.Domain;
using AshkanPayroll.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AshkanPayroll.Api.Controllers;

public sealed record CreatePayComponentRequest(string Code,string Name,PayComponentKind Kind,PayComponentBasis Basis,
    decimal Amount,bool IsTaxable,DateOnly EffectiveFrom,DateOnly? EffectiveTo);
public sealed record AssignPayComponentRequest(Guid EmployeeId,Guid PayComponentId,decimal? OverrideAmount,
    DateOnly EffectiveFrom,DateOnly? EffectiveTo);
public sealed record CreatePayrollRunRequest(int Year,int Month,string Currency,string JurisdictionCode="GEN");
public sealed record CreateTaxRuleRequest(string JurisdictionCode,string Code,string Name,decimal RatePercent,
    decimal? MonthlyTaxableCap,decimal MonthlyAllowance,DateOnly EffectiveFrom,DateOnly? EffectiveTo);
public sealed record CreatePayrollAdjustmentRequest(Guid EmployeeId,int Year,int Month,PayrollAdjustmentKind Kind,string Code,string Description,decimal Amount,bool IsTaxable=false);
public sealed record CreateInsuranceRuleRequest(string JurisdictionCode,string Code,string Name,
    decimal EmployeeRatePercent,decimal EmployerRatePercent,decimal? MonthlyContributionCap,
    DateOnly EffectiveFrom,DateOnly? EffectiveTo);

[ApiController,Authorize,Route("api/v1/payroll")]
public sealed class PayrollController(PayrollDbContext db):ControllerBase
{
    [HttpGet("components"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Components(CancellationToken ct)=>Ok(await db.PayComponents.AsNoTracking().OrderBy(x=>x.Code).ToListAsync(ct));

    [HttpPost("components"),Authorize(Roles="SystemAdmin,Payroll")]
    public async Task<IActionResult> CreateComponent(CreatePayComponentRequest r,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(r.Code)||string.IsNullOrWhiteSpace(r.Name)||r.Amount<0||
           (r.EffectiveTo.HasValue&&r.EffectiveTo<r.EffectiveFrom))return BadRequest(new{message="Pay component details are invalid."});
        var code=r.Code.Trim().ToUpperInvariant();
        if(await db.PayComponents.AnyAsync(x=>x.Code==code,ct))return Conflict(new{message="Component code already exists."});
        var item=new PayComponent{Code=code,Name=r.Name.Trim(),Kind=r.Kind,Basis=r.Basis,Amount=r.Amount,
            IsTaxable=r.IsTaxable,EffectiveFrom=r.EffectiveFrom,EffectiveTo=r.EffectiveTo};
        db.PayComponents.Add(item);await db.SaveChangesAsync(ct);return CreatedAtAction(nameof(Components),new{id=item.Id},item);
    }

    [HttpPost("employee-components"),Authorize(Roles="SystemAdmin,HR,Payroll")]
    public async Task<IActionResult> Assign(AssignPayComponentRequest r,CancellationToken ct)
    {
        if(r.OverrideAmount<0||(r.EffectiveTo.HasValue&&r.EffectiveTo<r.EffectiveFrom))return BadRequest();
        if(!await db.Employees.AnyAsync(x=>x.Id==r.EmployeeId&&x.IsActive,ct)||
           !await db.PayComponents.AnyAsync(x=>x.Id==r.PayComponentId&&x.IsActive,ct))return BadRequest(new{message="Active employee and component are required."});
        var item=new EmployeePayComponent{EmployeeId=r.EmployeeId,PayComponentId=r.PayComponentId,OverrideAmount=r.OverrideAmount,EffectiveFrom=r.EffectiveFrom,EffectiveTo=r.EffectiveTo};
        db.EmployeePayComponents.Add(item);await db.SaveChangesAsync(ct);return Ok(new{id=item.Id});
    }


    [HttpGet("adjustments"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Adjustments([FromQuery]int year,[FromQuery]int month,CancellationToken ct)
    {
        if(year<2000||year>2200||month<1||month>12)return BadRequest();
        var scoped=await DepartmentScope.ApplyAsync(db.Employees.AsNoTracking(),User,db,ct);
        var ids=scoped.Select(x=>x.Id);
        return Ok(await db.PayrollAdjustments.AsNoTracking().Include(x=>x.Employee).Where(x=>x.Year==year&&x.Month==month&&ids.Contains(x.EmployeeId))
            .OrderBy(x=>x.Employee!.EmployeeNumber).ThenBy(x=>x.Code).Select(x=>new{x.Id,x.EmployeeId,EmployeeName=x.Employee!.FirstName+" "+x.Employee.LastName,x.Year,x.Month,x.Kind,x.Code,x.Description,x.Amount,x.IsTaxable}).ToListAsync(ct));
    }

    [HttpPost("adjustments"),Authorize(Roles="SystemAdmin,HR,Payroll")]
    public async Task<IActionResult> CreateAdjustment(CreatePayrollAdjustmentRequest r,CancellationToken ct)
    {
        if(r.EmployeeId==Guid.Empty||r.Year<2000||r.Year>2200||r.Month<1||r.Month>12||r.Amount<=0||string.IsNullOrWhiteSpace(r.Code)||string.IsNullOrWhiteSpace(r.Description)||r.Code.Length>40||r.Description.Length>240) return BadRequest(new{message="Adjustment details are invalid."});
        if(!await DepartmentScope.CanAccessAsync(r.EmployeeId,User,db,ct))return NotFound();
        var employee=await db.Employees.AnyAsync(x=>x.Id==r.EmployeeId&&x.IsActive,ct);if(!employee)return BadRequest(new{message="Active employee is required."});
        var run=await db.PayrollRuns.FirstOrDefaultAsync(x=>x.Year==r.Year&&x.Month==r.Month,ct);
        if(run is not null&&run.Status is PayrollRunStatus.Approved or PayrollRunStatus.Paid or PayrollRunStatus.Closed)return Conflict(new{message="Adjustments cannot be added to an approved or closed payroll period."});
        var item=new PayrollAdjustment{EmployeeId=r.EmployeeId,Year=r.Year,Month=r.Month,Kind=r.Kind,Code=r.Code.Trim().ToUpperInvariant(),Description=r.Description.Trim(),Amount=decimal.Round(r.Amount,2,MidpointRounding.AwayFromZero),IsTaxable=r.IsTaxable,CreatedByUserId=Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid)?uid:null};
        db.PayrollAdjustments.Add(item);await db.SaveChangesAsync(ct);return Ok(new{id=item.Id});
    }

    [HttpGet("tax-rules"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> TaxRules([FromQuery]string? jurisdiction,CancellationToken ct)
    {
        var query=db.TaxRules.AsNoTracking().Where(x=>x.IsActive);
        if(!string.IsNullOrWhiteSpace(jurisdiction)) query=query.Where(x=>x.JurisdictionCode==jurisdiction.Trim().ToUpper());
        return Ok(await query.OrderBy(x=>x.JurisdictionCode).ThenBy(x=>x.Code).ToListAsync(ct));
    }

    [HttpPost("tax-rules"),Authorize(Roles="SystemAdmin")]
    public async Task<IActionResult> CreateTaxRule(CreateTaxRuleRequest r,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(r.JurisdictionCode)||string.IsNullOrWhiteSpace(r.Code)||string.IsNullOrWhiteSpace(r.Name)||
           r.RatePercent<0||r.RatePercent>100||r.MonthlyTaxableCap<0||r.MonthlyAllowance<0||
           (r.EffectiveTo.HasValue&&r.EffectiveTo<r.EffectiveFrom)) return BadRequest(new{message="Tax rule values are invalid."});
        var jurisdiction=r.JurisdictionCode.Trim().ToUpperInvariant();var code=r.Code.Trim().ToUpperInvariant();
        if(await db.TaxRules.AnyAsync(x=>x.JurisdictionCode==jurisdiction&&x.Code==code&&x.EffectiveFrom==r.EffectiveFrom,ct))return Conflict();
        var rule=new TaxRule{JurisdictionCode=jurisdiction,Code=code,Name=r.Name.Trim(),RatePercent=r.RatePercent,
            MonthlyTaxableCap=r.MonthlyTaxableCap,MonthlyAllowance=r.MonthlyAllowance,EffectiveFrom=r.EffectiveFrom,EffectiveTo=r.EffectiveTo};
        db.TaxRules.Add(rule);await db.SaveChangesAsync(ct);return Ok(rule);
    }

    [HttpGet("insurance-rules"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> InsuranceRules([FromQuery]string? jurisdiction,CancellationToken ct)
    {
        var query=db.InsuranceRules.AsNoTracking().Where(x=>x.IsActive);
        if(!string.IsNullOrWhiteSpace(jurisdiction)) query=query.Where(x=>x.JurisdictionCode==jurisdiction.Trim().ToUpper());
        return Ok(await query.OrderBy(x=>x.JurisdictionCode).ThenBy(x=>x.Code).ToListAsync(ct));
    }

    [HttpPost("insurance-rules"),Authorize(Roles="SystemAdmin")]
    public async Task<IActionResult> CreateInsuranceRule(CreateInsuranceRuleRequest r,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(r.JurisdictionCode)||string.IsNullOrWhiteSpace(r.Code)||string.IsNullOrWhiteSpace(r.Name)||
           r.EmployeeRatePercent<0||r.EmployeeRatePercent>100||r.EmployerRatePercent<0||r.EmployerRatePercent>100||
           r.MonthlyContributionCap<0||(r.EffectiveTo.HasValue&&r.EffectiveTo<r.EffectiveFrom))return BadRequest(new{message="Insurance rule values are invalid."});
        var jurisdiction=r.JurisdictionCode.Trim().ToUpperInvariant();var code=r.Code.Trim().ToUpperInvariant();
        if(await db.InsuranceRules.AnyAsync(x=>x.JurisdictionCode==jurisdiction&&x.Code==code&&x.EffectiveFrom==r.EffectiveFrom,ct))return Conflict();
        var rule=new InsuranceRule{JurisdictionCode=jurisdiction,Code=code,Name=r.Name.Trim(),
            EmployeeRatePercent=r.EmployeeRatePercent,EmployerRatePercent=r.EmployerRatePercent,
            MonthlyContributionCap=r.MonthlyContributionCap,EffectiveFrom=r.EffectiveFrom,EffectiveTo=r.EffectiveTo};
        db.InsuranceRules.Add(rule);await db.SaveChangesAsync(ct);return Ok(rule);
    }

    [HttpGet("runs"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Runs(CancellationToken ct)=>Ok(await db.PayrollRuns.AsNoTracking().OrderByDescending(x=>x.Year).ThenByDescending(x=>x.Month)
        .Select(x=>new{x.Id,x.Year,x.Month,x.Currency,x.JurisdictionCode,x.Status,x.EmployeeCount,x.TotalEarnings,x.TotalDeductions,x.TotalNetPay,x.CreatedAtUtc,x.CalculatedAtUtc,x.ApprovedAtUtc}).ToListAsync(ct));

    [HttpGet("analytics"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> Analytics([FromQuery]int? year,[FromQuery]string? currency,CancellationToken ct)
    {
        var runsQuery=db.PayrollRuns.AsNoTracking().Where(x=>x.Status==PayrollRunStatus.Calculated||
            x.Status==PayrollRunStatus.PendingApproval||x.Status==PayrollRunStatus.Approved||x.Status==PayrollRunStatus.Paid);
        if(year.HasValue) runsQuery=runsQuery.Where(x=>x.Year==year.Value);
        if(!string.IsNullOrWhiteSpace(currency)) runsQuery=runsQuery.Where(x=>x.Currency==currency.Trim().ToUpperInvariant());
        var runs=await runsQuery.OrderBy(x=>x.Year).ThenBy(x=>x.Month)
            .Select(x=>new{x.Id,x.Year,x.Month,x.Currency,x.Status,x.EmployeeCount,x.TotalEarnings,x.TotalDeductions,x.TotalNetPay}).ToListAsync(ct);
        var latest=await runsQuery.OrderByDescending(x=>x.Year).ThenByDescending(x=>x.Month).FirstOrDefaultAsync(ct);
        var departments=new List<object>();
        if(latest is not null)
        {
            var departmentRows=await db.PayrollLines.AsNoTracking()
                .Where(x=>x.PayrollRunId==latest.Id)
                .Join(db.Employees.AsNoTracking(),line=>line.EmployeeId,employee=>employee.Id,(line,employee)=>new{employee.Department,line.GrossPay,line.NetPay,line.Deductions})
                .GroupBy(x=>x.Department)
                .Select(g=>new{department=g.Key,employeeCount=g.Count(),grossPay=g.Sum(x=>x.GrossPay),netPay=g.Sum(x=>x.NetPay),deductions=g.Sum(x=>x.Deductions)})
                .OrderByDescending(x=>x.grossPay).ToListAsync(ct);
            departments=departmentRows.Cast<object>().ToList();
        }
        return Ok(new{
            runCount=runs.Count,
            employeeCount=runs.OrderByDescending(x=>x.Year).ThenByDescending(x=>x.Month).Select(x=>x.EmployeeCount).LastOrDefault(),
            totalGross=runs.Sum(x=>x.TotalEarnings),totalDeductions=runs.Sum(x=>x.TotalDeductions),
            totalNet=runs.Sum(x=>x.TotalNetPay),
            currencies=runs.Select(x=>x.Currency).Distinct().ToList(),
            monthly=runs.GroupBy(x=>new{x.Year,x.Month,x.Currency}).OrderBy(g=>g.Key.Year).ThenBy(g=>g.Key.Month)
                .Select(g=>new{g.Key.Year,g.Key.Month,g.Key.Currency,gross=g.Sum(x=>x.TotalEarnings),net=g.Sum(x=>x.TotalNetPay),employees=g.Max(x=>x.EmployeeCount)}).ToList(),
            statuses=runs.GroupBy(x=>x.Status).Select(g=>new{status=g.Key.ToString(),count=g.Count()}).ToList(),
            latestRunDepartments=departments
        });
    }

    [HttpPost("runs"),Authorize(Roles="SystemAdmin,Payroll")]
    public async Task<IActionResult> CreateRun(CreatePayrollRunRequest r,CancellationToken ct)
    {
        if(r.Year<2000||r.Year>2200||r.Month<1||r.Month>12||string.IsNullOrWhiteSpace(r.Currency)||r.Currency.Trim().Length!=3)
            return BadRequest(new{message="Payroll period or currency is invalid."});
        if(await db.PayrollRuns.AnyAsync(x=>x.Year==r.Year&&x.Month==r.Month,ct))return Conflict(new{message="A payroll run already exists for this period."});
        var run=new PayrollRun{Year=r.Year,Month=r.Month,Currency=r.Currency.Trim().ToUpperInvariant(),JurisdictionCode=string.IsNullOrWhiteSpace(r.JurisdictionCode)?"GEN":r.JurisdictionCode.Trim().ToUpperInvariant()};
        db.PayrollRuns.Add(run);await db.SaveChangesAsync(ct);return CreatedAtAction(nameof(RunDetails),new{id=run.Id},new{id=run.Id,run.Status});
    }

    [HttpPost("runs/{id:guid}/calculate"),Authorize(Roles="SystemAdmin,Payroll")]
    public async Task<IActionResult> Calculate(Guid id,CancellationToken ct)
    {
        var run=await db.PayrollRuns.Include(x=>x.Lines).ThenInclude(x=>x.Items).FirstOrDefaultAsync(x=>x.Id==id,ct);
        if(run is null)return NotFound();
        if(run.Status is PayrollRunStatus.Approved or PayrollRunStatus.Paid or PayrollRunStatus.Cancelled)return Conflict(new{message="This payroll run can no longer be recalculated."});
        var start=new DateOnly(run.Year,run.Month,1);var end=start.AddMonths(1).AddDays(-1);
        var scopedEmployees=await DepartmentScope.ApplyAsync(db.Employees.AsQueryable(),User,db,ct); var employees=await scopedEmployees.Where(x=>x.IsActive).OrderBy(x=>x.EmployeeNumber).ToListAsync(ct);
        var employeeIds=employees.Select(x=>x.Id).ToList(); var periodAdjustments=await db.PayrollAdjustments.Where(x=>x.Year==run.Year&&x.Month==run.Month&&employeeIds.Contains(x.EmployeeId)).ToListAsync(ct); var contracts=await db.EmployeeContracts.Where(x=>employeeIds.Contains(x.EmployeeId)&&x.Status==ContractStatus.Active&&x.StartDate<=end&&(x.EndDate==null||x.EndDate>=start)).ToListAsync(ct);
        var assignments=await db.EmployeePayComponents.Include(x=>x.PayComponent)
            .Where(x=>employeeIds.Contains(x.EmployeeId)&&x.IsActive&&x.EffectiveFrom<=end&&(x.EffectiveTo==null||x.EffectiveTo>=start)&&x.PayComponent!.IsActive&&x.PayComponent.EffectiveFrom<=end&&(x.PayComponent.EffectiveTo==null||x.PayComponent.EffectiveTo>=start)).ToListAsync(ct);
        var taxRules=await db.TaxRules.Where(x=>x.IsActive&&x.JurisdictionCode==run.JurisdictionCode&&x.EffectiveFrom<=end&&(x.EffectiveTo==null||x.EffectiveTo>=start)).ToListAsync(ct);
        var insuranceRules=await db.InsuranceRules.Where(x=>x.IsActive&&x.JurisdictionCode==run.JurisdictionCode&&x.EffectiveFrom<=end&&(x.EffectiveTo==null||x.EffectiveTo>=start)).ToListAsync(ct);
        if(taxRules.Count>1||insuranceRules.Count>1)
            return Conflict(new{message="Only one active tax rule and one active insurance rule per jurisdiction are supported in this phase. Configure a single consolidated rule for the period."});
        db.PayrollLines.RemoveRange(run.Lines);
        run.Lines.Clear();
        foreach(var employee in employees)
        {
            var contract=contracts.Where(x=>x.EmployeeId==employee.Id).OrderByDescending(x=>x.StartDate).FirstOrDefault();
            var baseSalary=contract?.BaseSalary??employee.BaseSalary;
            if(baseSalary<0) return BadRequest(new{message=$"Employee {employee.EmployeeNumber} has an invalid base salary."});
            var line=new PayrollLine{PayrollRunId=run.Id,EmployeeId=employee.Id,BaseSalary=baseSalary,Currency=run.Currency};
            foreach(var assignment in assignments.Where(x=>x.EmployeeId==employee.Id))
            {
                var component=assignment.PayComponent!;
                var basis=assignment.OverrideAmount??component.Amount;
                var amount=component.Basis==PayComponentBasis.PercentageOfBaseSalary
                    ?decimal.Round(baseSalary*basis/100m,2,MidpointRounding.AwayFromZero):decimal.Round(basis,2,MidpointRounding.AwayFromZero);
                if(amount==0)continue;
                line.Items.Add(new PayrollLineItem{ComponentCode=component.Code,ComponentName=component.Name,Kind=component.Kind,Amount=amount,IsTaxable=component.IsTaxable});
                if(component.Kind==PayComponentKind.Earning)line.Earnings+=amount;else line.Deductions+=amount;
            }
            foreach(var adjustment in periodAdjustments.Where(x=>x.EmployeeId==employee.Id))
            {
                line.Items.Add(new PayrollLineItem{ComponentCode=adjustment.Code,ComponentName=adjustment.Description,Kind=adjustment.Kind==PayrollAdjustmentKind.Earning?PayComponentKind.Earning:PayComponentKind.Deduction,Amount=adjustment.Amount,IsTaxable=adjustment.IsTaxable});
                if(adjustment.Kind==PayrollAdjustmentKind.Earning)line.Earnings+=adjustment.Amount;else line.Deductions+=adjustment.Amount;
            }
            line.GrossPay=baseSalary+line.Earnings;
            line.TaxableIncome=line.Items.Where(x=>x.Kind==PayComponentKind.Earning&&x.IsTaxable).Sum(x=>x.Amount)+baseSalary;
            if(taxRules.Count==1)
            {
                var rule=taxRules[0];
                var taxBase=Math.Max(0,line.TaxableIncome-rule.MonthlyAllowance);
                if(rule.MonthlyTaxableCap.HasValue)taxBase=Math.Min(taxBase,rule.MonthlyTaxableCap.Value);
                line.IncomeTax=decimal.Round(taxBase*rule.RatePercent/100m,2,MidpointRounding.AwayFromZero);
                line.Items.Add(new PayrollLineItem{ComponentCode="INCOME_TAX",ComponentName=rule.Name,Kind=PayComponentKind.Deduction,Amount=line.IncomeTax,IsTaxable=false});
            }
            if(insuranceRules.Count==1)
            {
                var rule=insuranceRules[0];var insuranceBase=rule.MonthlyContributionCap.HasValue?Math.Min(line.GrossPay,rule.MonthlyContributionCap.Value):line.GrossPay;
                line.EmployeeInsurance=decimal.Round(insuranceBase*rule.EmployeeRatePercent/100m,2,MidpointRounding.AwayFromZero);
                line.EmployerInsurance=decimal.Round(insuranceBase*rule.EmployerRatePercent/100m,2,MidpointRounding.AwayFromZero);
                line.Items.Add(new PayrollLineItem{ComponentCode="EMPLOYEE_INSURANCE",ComponentName=rule.Name+" (Employee)",Kind=PayComponentKind.Deduction,Amount=line.EmployeeInsurance,IsTaxable=false});
            }
            line.Deductions+=line.IncomeTax+line.EmployeeInsurance;
            line.NetPay=line.GrossPay-line.Deductions;
            if(line.NetPay<0)return BadRequest(new{message=$"Deductions exceed gross pay for employee {employee.EmployeeNumber}."});
            run.Lines.Add(line);
        }
        run.EmployeeCount=run.Lines.Count;run.TotalEarnings=run.Lines.Sum(x=>x.GrossPay);
        run.TotalDeductions=run.Lines.Sum(x=>x.Deductions);run.TotalNetPay=run.Lines.Sum(x=>x.NetPay);
        run.Status=PayrollRunStatus.Calculated;run.CalculatedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);return Ok(new{run.Id,run.EmployeeCount,run.TotalEarnings,run.TotalDeductions,run.TotalNetPay,TotalEmployerInsurance=run.Lines.Sum(x=>x.EmployerInsurance),run.Status});
    }

    [HttpPost("runs/{id:guid}/submit"),Authorize(Roles="SystemAdmin,Payroll")]
    public async Task<IActionResult> Submit(Guid id,CancellationToken ct)
    {
        var run=await db.PayrollRuns.FindAsync([id],ct);if(run is null)return NotFound();
        if(run.Status!=PayrollRunStatus.Calculated)return Conflict(new{message="Only a calculated payroll run can be submitted."});
        run.Status=PayrollRunStatus.PendingApproval;await db.SaveChangesAsync(ct);return NoContent();
    }

    [HttpPost("runs/{id:guid}/approve"),Authorize(Roles="SystemAdmin")]
    public async Task<IActionResult> Approve(Guid id,CancellationToken ct)
    {
        var run=await db.PayrollRuns.FindAsync([id],ct);if(run is null)return NotFound();
        if(run.Status!=PayrollRunStatus.PendingApproval)return Conflict(new{message="Only submitted payroll runs can be routed to approval."});
        return Conflict(new{message="Direct approval is disabled. Start and complete the staged approval workflow at /api/v1/payroll-workflow."});
    }

    [HttpPost("runs/{id:guid}/mark-paid"),Authorize(Roles="SystemAdmin,Payroll")]
    public async Task<IActionResult> MarkPaid(Guid id,CancellationToken ct)
    {
        var run=await db.PayrollRuns.FindAsync([id],ct);if(run is null)return NotFound();
        if(run.Status!=PayrollRunStatus.Approved)return Conflict(new{message="Only approved payroll runs can be marked as paid."});
        run.Status=PayrollRunStatus.Paid;await db.SaveChangesAsync(ct);return NoContent();
    }

    [HttpPost("runs/{id:guid}/close"),Authorize(Roles="SystemAdmin")]
    public async Task<IActionResult> Close(Guid id,CancellationToken ct)
    {
        var run=await db.PayrollRuns.FirstOrDefaultAsync(x=>x.Id==id,ct);if(run is null)return NotFound();
        if(run.Status!=PayrollRunStatus.Paid)return Conflict(new{message="Only a paid payroll run can be closed."});
        run.Status=PayrollRunStatus.Closed;run.ClosedAtUtc=DateTime.UtcNow;
        var raw=User.FindFirstValue(ClaimTypes.NameIdentifier);run.ClosedByUserId=Guid.TryParse(raw,out var uid)?uid:null;
        await db.SaveChangesAsync(ct);return NoContent();
    }

    [HttpGet("runs/{id:guid}"),Authorize(Roles="SystemAdmin,HR,Payroll,Viewer")]
    public async Task<IActionResult> RunDetails(Guid id,CancellationToken ct)
    {
        var run=await db.PayrollRuns.AsNoTracking().Include(x=>x.Lines).ThenInclude(x=>x.Employee)
            .Include(x=>x.Lines).ThenInclude(x=>x.Items).FirstOrDefaultAsync(x=>x.Id==id,ct);
        if(run is null)return NotFound();
        return Ok(new{id=run.Id,run.Year,run.Month,run.Currency,run.Status,run.EmployeeCount,run.TotalEarnings,run.TotalDeductions,run.TotalNetPay,
            lines=run.Lines.Select(l=>new{l.Id,l.EmployeeId,EmployeeName=l.Employee!.FirstName+" "+l.Employee.LastName,l.BaseSalary,l.Earnings,l.Deductions,l.GrossPay,l.NetPay,l.Currency,items=l.Items})});
    }
}
