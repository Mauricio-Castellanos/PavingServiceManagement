# Functional checks

Use an isolated local Development database with fictional records. Sign out before switching roles. Keep both request numbers and the separate job number.

| Check | Action | Expected result |
| --- | --- | --- |
| Public access | Open the dashboard signed out. Then submit an empty service form. | The dashboard asks for sign-in. Invalid fields show errors. |
| Guest submission | Submit a request for Demo Duplicate with the customer demo email. | A reference number appears. The administrator can see the request. |
| Create | Sign in as the customer. Request driveway paving for Jordan Lee using the example in the README. | The details page shows a new ID and New status. |
| Read | Return to Dashboard. Filter by Jordan and New. Open View. | The saved address and ID match. The guest submission is absent even if the email matches. |
| Update | Edit project details to “Two parking spaces” and save. Refresh. | The same request number shows the revised text. |
| Ownership | Register another customer and open Jordan's detail and edit URLs. | The app withholds the record from the other account. |
| Delete | Sign in as administrator. Verify the guest's ID, choose Delete request, first choose Keep request, then repeat and confirm Delete permanently. | The first visit preserves the row. The confirmed deletion removes it. A subsequent search no longer returns that ID. |
| Schedule | Schedule Jordan's request for tomorrow with the demo employee and an estimate of 2500. | A linked job is created. A second job and deletion of the scheduled request are blocked. |
| Weather | On Job weather, use 10001. Try an invalid ZIP and then restore the original. | When online, the valid ZIP shows New York, temperatures, precipitation and a highlighted day. Missing data does not prevent progress updates. |
| Reschedule | As administrator, use Edit schedule to revise the estimate. | The job keeps its ID and the new value is visible to the customer. |
| Employee | Sign in as employee. Open the assigned job. Change status to In Progress and save a note. | The employee can update progress. Administrator schedule and request-list routes remain restricted. |
| Customer privacy | Return as the original customer. Open the request again. | Updated status and estimate appear. Staff notes stay private. |
| Persistence | Stop and restart the app with the same data folder. Sign in again. | The updated job remains and the deleted request stays absent. |
| Responsive layout | Compare the dashboard and job at desktop and 375 px widths. | Rows stack into labeled cards. The forecast fits the phone layout. |

**Cancellation check.** Cancel a separate new request. It should remain in the list with Cancelled status until an administrator deletes it.
