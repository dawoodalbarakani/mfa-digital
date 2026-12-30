using MfaDigital.Api.Modules.ConsularCases.Domain;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class ConsularCaseDecisionRuleTests
{
    [Theory]
    [InlineData(CaseReviewOutcome.RecommendApproval, ConsularCaseStatus.Approved, true)]
    [InlineData(CaseReviewOutcome.RecommendApproval, ConsularCaseStatus.Rejected, false)]
    [InlineData(CaseReviewOutcome.RecommendRejection, ConsularCaseStatus.Rejected, true)]
    [InlineData(CaseReviewOutcome.RecommendRejection, ConsularCaseStatus.Approved, false)]
    [InlineData(CaseReviewOutcome.ContinueReview, ConsularCaseStatus.Approved, false)]
    [InlineData(CaseReviewOutcome.RequestDocuments, ConsularCaseStatus.Rejected, false)]
    public void Final_decision_must_match_the_latest_recommendation(
        CaseReviewOutcome? recommendation,
        ConsularCaseStatus decision,
        bool expected)
    {
        Assert.Equal(expected, CaseWorkflowRules.IsDecisionConsistent(recommendation, decision));
    }

    [Theory]
    [InlineData(ConsularCaseStatus.Open, false)]
    [InlineData(ConsularCaseStatus.Assigned, true)]
    [InlineData(ConsularCaseStatus.InReview, false)]
    [InlineData(ConsularCaseStatus.AwaitingDocuments, false)]
    [InlineData(ConsularCaseStatus.Approved, false)]
    [InlineData(ConsularCaseStatus.Rejected, false)]
    [InlineData(ConsularCaseStatus.Closed, false)]
    public void Assignment_replacement_is_only_allowed_before_review(
        ConsularCaseStatus status,
        bool expected)
    {
        Assert.Equal(expected, CaseWorkflowRules.CanAssign(status));
    }
}
