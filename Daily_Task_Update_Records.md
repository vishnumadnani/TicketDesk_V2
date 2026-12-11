# Daily Task Update Records
**Employee Name:** Vishnu Madnani  
**Daily Reporting Time:** 05:45 PM  

---

### 📋 Today's Update (11-12-2026)
*(Click the copy button on the top right of this block to copy directly for Head)*

```text
Name: Vishnu Madnani
Date: 11-12-2026
Today's Task Update
Project TicketDesk:- Ticket Activity > ApproveTask TicketEvent Logging & Status Fix
====================================================================================

#TicketDesk:-
---------
=> Added TicketEvent.CreateActivityEvent logging in GetApprovedTask (TicketActivityController.cs) when a ticket is approved via Approve Task.
=> Set TicketEvent.Status = "Approved" so the approval status is properly recorded in the TicketEvents table instead of NULL.
=> Added TODO: Added By Vishnu 11-12-2026 tracking comment and verified TicketEvents entry in UI and database.
```

---

### 📋 Previous Update (10-12-2026)

```text
Name: Vishnu Madnani
Date: 10-12-2026
Today's Task Update
Project TicketDesk:- User Administration & Application Settings > Edit User Roles Multi-Select UI & Validation Fixes
==============================================================================================================

#TicketDesk:-
---------
=> Fixed Edit User modal layout overlap where Head & HOD dropdowns were overlapping inside the Roles multi-select box.
=> Replaced Edit User Roles Select2 with custom Tag Multi-Select UI & logic matching Application Settings (Default New User Roles).
=> Added compact 42px default height with manual resize support (resize: both) and hidden modal scrollbar for clean Edit User form layout.
=> Fixed inner search input border/box-shadow, arrow (v / ^) open-collapse toggle, and "No more roles" / "No matching roles" empty states.
=> Added safety resets in openEditUserModal (clearing previous user ID/roles and disabling Save button on load failure).
=> Fixed trimmed & case-insensitive role/tag matching in _TagMultiSelect.cshtml so all selected items hide properly from the dropdown list.
```

---

### 📋 Previous Update (30-10-2026)

```text
Name: Vishnu Madnani
Date: 30-10-2026
Today's Task Update
Project TicketDesk:- Ticket Center & Reports > Sorting, Pagination & UI Fixes
Project CLV:- Packet Tracking > Action Button Duplicate Fix
==============================================================================================================

#TicketDesk:-
---------
=> Fixed ticket center sorting issue where tickets were getting grouped by project instead of direct single-column sort.
=> Updated stored procedure usp_GetTickets_V1 to ensure true global ASC and DESC order across all table columns.
=> Defaulted initial table view to Ticket ID Ascending (min-to-max order) across all tabs (Unassigned, My Assigned, My Tickets, Open Tickets, Live, Hold).
=> Resolved blank white screen issue in Reports page (/reports) caused by fadeOut during column sorting and pagination.
=> Integrated modern loading overlay (#kiraTableLoadingOverlay) in Reports list for smooth user experience during data fetch.
=> Updated stored procedure usp_GetReportsTickets to support true global column sorting without forced project partitioning.
=> Tested sorting across all header columns and successfully built and synced changes to GitHub repository.

#CLV [Packet Tracking]:-
------------------------
=> Resolved duplicate Action button issue in Packet Issue Return Details table where double action buttons were showing on multiple rows.
=> Verified and ensured single Action button is displayed accurately on the active transaction row.
```

```text
Name: Vishnu Madnani
Date: 29-10-2026
Today's Task Update
Project TicketDesk:- Reports & Ticket Center > Navigation & Pagination Flow
==============================================================================================================

#TicketDesk:-
---------
=> Resolve unexpected "1000000" rows per page dropdown issue.
=> Fix Reports breadcrumb navigation to prevent invalid /tickets/reports route.
=> Add controller guard in TicketCenter to safely redirect reports list to Reports page.
=> Add pagination guard in FilterBar to prevent arbitrary large page sizes.
=> Verify build and sync changes to GitHub repository.
```

---

### 📋 Previous Update (27-10-2026 & 28-10-2026)

```text
Name: Vishnu Madnani
Date: 27-10-2026  & 28-10-2026
Today's Task Update
Project CLV:- Packet Tracking > Packet Planning List
==============================================================================================================

#CLV:-
---------
=> Bring Action button in Packet Tracking.
=> Bring Delete Plan in Packet Planning List.
=> Remove duplication entry in Packet Tracking.

#CLV [Packet Planning List(28-10-2026)]:-
-------------------------------------------
=> Remove Damage plan in Packet Planning List and bring a checker plan entry back in packet planning list.
```
