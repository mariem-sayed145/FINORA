/**
 * Client-side permission and user session helpers matching backend PermissionConstants.
 * Note: UI permission checks only tailor navigation and button availability;
 * authoritative authorization is always enforced by the ASP.NET Core backend.
 */

export const PERMS = {
  // Identity
  UsersRead: 'Identity.Users.Read',
  UsersCreate: 'Identity.Users.Create',
  UsersUpdate: 'Identity.Users.Update',
  UsersDeactivate: 'Identity.Users.Deactivate',
  RolesRead: 'Identity.Roles.Read',
  RolesManage: 'Identity.Roles.Manage',
  PermissionsRead: 'Identity.Permissions.Read',
  PermissionsAssign: 'Identity.Permissions.Assign',

  // Organization
  DepartmentsRead: 'Organization.Departments.Read',
  DepartmentsCreate: 'Organization.Departments.Create',
  DepartmentsUpdate: 'Organization.Departments.Update',
  DepartmentsActivate: 'Organization.Departments.Activate',
  EmployeesRead: 'Organization.Employees.Read',
  EmployeesCreate: 'Organization.Employees.Create',
  EmployeesUpdate: 'Organization.Employees.Update',
  EmployeesActivate: 'Organization.Employees.Activate',

  // CRM
  LeadsRead: 'CRM.Leads.Read',
  LeadsCreate: 'CRM.Leads.Create',
  LeadsUpdate: 'CRM.Leads.Update',
  LeadsQualify: 'CRM.Leads.Qualify',
  OpportunitiesRead: 'CRM.Opportunities.Read',
  OpportunitiesCreate: 'CRM.Opportunities.Create',
  OpportunitiesUpdate: 'CRM.Opportunities.Update',
  OpportunitiesMoveStage: 'CRM.Opportunities.MoveStage',
  OpportunitiesClose: 'CRM.Opportunities.Close',
  OpportunitiesConvert: 'CRM.Opportunities.Convert',
  ClientsRead: 'CRM.Clients.Read',
  ClientsCreate: 'CRM.Clients.Create',
  ClientsUpdate: 'CRM.Clients.Update',
  ClientsActivate: 'CRM.Clients.Activate',
  ClientsDelete: 'CRM.Clients.Delete',
  ActivitiesRead: 'CRM.Activities.Read',
  ActivitiesCreate: 'CRM.Activities.Create',

  // Services & Contracts
  CatalogRead: 'Services.Catalog.Read',
  CatalogCreate: 'Services.Catalog.Create',
  CatalogUpdate: 'Services.Catalog.Update',
  CatalogActivate: 'Services.Catalog.Activate',
  ContractsRead: 'Services.Contracts.Read',
  ContractsCreate: 'Services.Contracts.Create',
  ContractsUpdate: 'Services.Contracts.Update',
  ContractsActivate: 'Services.Contracts.Activate',
  ContractsSuspend: 'Services.Contracts.Suspend',
  ContractsComplete: 'Services.Contracts.Complete',
  ContractsTerminate: 'Services.Contracts.Terminate',
  ContractServicesRead: 'Services.ContractServices.Read',
  ContractServicesManage: 'Services.ContractServices.Manage',

  // Operations
  AssignmentsRead: 'Operations.Assignments.Read',
  AssignmentsCreate: 'Operations.Assignments.Create',
  AssignmentsAssignManager: 'Operations.Assignments.AssignManager',
  AssignmentsManageLifecycle: 'Operations.Assignments.ManageLifecycle',
  AssignmentsComplete: 'Operations.Assignments.Complete',
  TasksRead: 'Operations.Tasks.Read',
  TasksCreate: 'Operations.Tasks.Create',
  TasksUpdate: 'Operations.Tasks.Update',
  TasksAssign: 'Operations.Tasks.Assign',
  TasksUpdateStatus: 'Operations.Tasks.UpdateStatus',
  WorkloadRead: 'Operations.Workload.Read',
  TimesheetsRead: 'Operations.Timesheets.Read',
  TimesheetsCreate: 'Operations.Timesheets.Create',
  TimesheetsUpdate: 'Operations.Timesheets.Update',
  TimesheetsSubmit: 'Operations.Timesheets.Submit',
  TimesheetsReview: 'Operations.Timesheets.Review',
  PerformanceRead: 'Performance.Read',

  // Documents
  DocumentsRead: 'Documents.Read',
  DocumentsUpload: 'Documents.Upload',
  DocumentsUpdate: 'Documents.Update',
  DocumentsDelete: 'Documents.Delete',
  DocumentsAssociate: 'Documents.Associate',

  // Billing
  InvoicesRead: 'Billing.Invoices.Read',
  InvoicesCreate: 'Billing.Invoices.Create',
  InvoicesUpdate: 'Billing.Invoices.Update',
  InvoicesIssue: 'Billing.Invoices.Issue',
  InvoicesCancel: 'Billing.Invoices.Cancel',
  InvoicesCredit: 'Billing.Invoices.Credit',
  PaymentsRead: 'Billing.Payments.Read',
  PaymentsRecord: 'Billing.Payments.Record',
  PaymentsReverse: 'Billing.Payments.Reverse',

  // Expenses
  ExpenseCategoriesRead: 'Expenses.Categories.Read',
  ExpenseCategoriesManage: 'Expenses.Categories.Manage',
  ExpensesRead: 'Expenses.Read',
  ExpensesCreate: 'Expenses.Create',
  ExpensesUpdate: 'Expenses.Update',
  ExpensesReview: 'Expenses.Review',

  // Accounting
  AccountsRead: 'Accounting.Accounts.Read',
  AccountsManage: 'Accounting.Accounts.Manage',
  JournalEntriesRead: 'Accounting.JournalEntries.Read',
  JournalEntriesCreate: 'Accounting.JournalEntries.Create',
  JournalEntriesUpdate: 'Accounting.JournalEntries.Update',
  JournalEntriesDelete: 'Accounting.JournalEntries.Delete',
  JournalEntriesPost: 'Accounting.JournalEntries.Post',
  JournalEntriesReverse: 'Accounting.JournalEntries.Reverse',
  LedgerRead: 'Accounting.Ledger.Read',
  BalancesRead: 'Accounting.Balances.Read',
  TrialBalanceRead: 'Accounting.TrialBalance.Read',
  AccountingReconcile: 'Accounting.Reconcile',

  // Reports
  ReportsGenerate: 'Reports.Generate',
  ReportsRevenueRead: 'Reports.Revenue.Read',
  ReportsExpensesRead: 'Reports.Expenses.Read',
  ReportsProfitAndLossRead: 'Reports.ProfitAndLoss.Read',
  ReportsCashFlowRead: 'Reports.CashFlow.Read',
  ReportsTrialBalanceRead: 'Reports.TrialBalance.Read',
  ReportsFinancialKpisRead: 'Reports.FinancialKpis.Read',
  ReportsAccountsReceivableRead: 'Reports.AccountsReceivable.Read',
  ReportsOperationalKpisRead: 'Reports.OperationalKpis.Read',

  // AI
  AiFinancialAnalysisRequest: 'Ai.FinancialAnalysis.Request',
  AiAnomalyDetectionRequest: 'Ai.AnomalyDetection.Request',
  AiCashFlowForecastRequest: 'Ai.CashFlowForecast.Request',
  AiReportSummaryRequest: 'Ai.ReportSummary.Request',
  AiRead: 'Ai.Read',

  // Dashboards
  DashboardsManagementRead: 'Dashboards.Management.Read',
  DashboardsFinanceRead: 'Dashboards.Finance.Read',
  DashboardsManagerRead: 'Dashboards.Manager.Read',
  DashboardsEmployeeRead: 'Dashboards.Employee.Read',

  // Audit & Jobs
  AuditRead: 'Audit.Read',
  JobsRead: 'Jobs.Read',
  JobsCancel: 'Jobs.Cancel',
};

export const DASHBOARD_VIEWS = [
  { key: 'management', permission: PERMS.DashboardsManagementRead, en: 'Management', ar: 'الإدارة التنفيذية' },
  { key: 'finance', permission: PERMS.DashboardsFinanceRead, en: 'Finance', ar: 'المالية' },
  { key: 'manager', permission: PERMS.DashboardsManagerRead, requiresEmployee: true, en: 'Manager', ar: 'المدير' },
  { key: 'employee', permission: PERMS.DashboardsEmployeeRead, requiresEmployee: true, en: 'My Workspace', ar: 'مساحة عملي' },
];

export function getStoredUser() {
  try {
    const raw = localStorage.getItem('finora_user');
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export function storeUser(user) {
  if (user) {
    localStorage.setItem('finora_user', JSON.stringify(user));
  } else {
    localStorage.removeItem('finora_user');
  }
  window.dispatchEvent(new CustomEvent('finora:user-updated'));
}

export function hasPermission(permission, user = getStoredUser()) {
  if (!permission) return true;
  if (!user) return false;
  const perms = Array.isArray(user.permissions) ? user.permissions : [];
  if (perms.includes(permission)) return true;
  const roles = Array.isArray(user.roles) ? user.roles : [];
  // Fallback when user cache exists before /auth/me finishes and permissions were omitted
  return perms.length === 0 && roles.includes('Admin');
}

export function hasAnyPermission(permissions, user = getStoredUser()) {
  if (!permissions || permissions.length === 0) return true;
  return permissions.some((p) => hasPermission(p, user));
}

export function hasAllPermissions(permissions, user = getStoredUser()) {
  if (!permissions || permissions.length === 0) return true;
  return permissions.every((p) => hasPermission(p, user));
}

export function getAvailableDashboards(user = getStoredUser()) {
  const employeeId = user?.employeeId ?? user?.EmployeeId;
  const hasEmployeeLink = Boolean(employeeId && employeeId !== '00000000-0000-0000-0000-000000000000');
  return DASHBOARD_VIEWS.filter((view) =>
    hasPermission(view.permission, user) && (!view.requiresEmployee || hasEmployeeLink),
  );
}

export const ROUTE_PERMISSIONS = {
  leads: [PERMS.LeadsRead],
  opportunities: [PERMS.OpportunitiesRead],
  clients: [PERMS.ClientsRead],
  'crm-activities': [PERMS.ActivitiesRead],
  contracts: [PERMS.ContractsRead],
  services: [PERMS.CatalogRead],
  'contracted-services': [PERMS.ContractServicesRead],
  assignments: [PERMS.AssignmentsRead],
  tasks: [PERMS.TasksRead],
  timesheets: [PERMS.TimesheetsRead],
  documents: [PERMS.DocumentsRead],
  invoices: [PERMS.InvoicesRead],
  payments: [PERMS.PaymentsRead],
  expenses: [PERMS.ExpensesRead],
  'expense-categories': [PERMS.ExpenseCategoriesRead],
  accounting: [
    PERMS.AccountsRead,
    PERMS.JournalEntriesRead,
    PERMS.LedgerRead,
    PERMS.BalancesRead,
    PERMS.TrialBalanceRead,
  ],
  reports: [
    PERMS.ReportsRevenueRead,
    PERMS.ReportsExpensesRead,
    PERMS.ReportsProfitAndLossRead,
    PERMS.ReportsCashFlowRead,
    PERMS.ReportsTrialBalanceRead,
    PERMS.ReportsFinancialKpisRead,
    PERMS.ReportsAccountsReceivableRead,
    PERMS.ReportsOperationalKpisRead,
    PERMS.ReportsGenerate,
  ],
  ai: [
    PERMS.AiRead,
    PERMS.AiFinancialAnalysisRequest,
    PERMS.AiAnomalyDetectionRequest,
    PERMS.AiCashFlowForecastRequest,
    PERMS.AiReportSummaryRequest,
  ],
  jobs: [PERMS.JobsRead],
  'audit-logs': [PERMS.AuditRead],
  employees: [PERMS.EmployeesRead],
  departments: [PERMS.DepartmentsRead],
  users: [PERMS.UsersRead, PERMS.RolesRead, PERMS.PermissionsRead],
  notifications: [],
};

export function canAccessRoute(routeKey, user = getStoredUser()) {
  const cleanKey = String(routeKey ?? '').replace(/^\//, '');
  if (!cleanKey) return true;
  const required = ROUTE_PERMISSIONS[cleanKey];
  if (!required || required.length === 0) return true;
  return hasAnyPermission(required, user);
}

export const NAV_GROUPS = [
  {
    key: 'business',
    title: { en: 'Business', ar: 'الأعمال' },
    items: [
      { key: 'leads', en: 'Leads', ar: 'العملاء المحتملون' },
      { key: 'opportunities', en: 'Opportunities', ar: 'فرص البيع' },
      { key: 'clients', en: 'Clients', ar: 'العملاء' },
      { key: 'crm-activities', en: 'CRM Activities', ar: 'أنشطة CRM' },
      { key: 'contracts', en: 'Contracts', ar: 'العقود' },
      { key: 'services', en: 'Service Catalog', ar: 'كتالوج الخدمات' },
      { key: 'contracted-services', en: 'Contracted Services', ar: 'الخدمات المتعاقد عليها' },
    ],
  },
  {
    key: 'operations',
    title: { en: 'Operations', ar: 'العمليات' },
    items: [
      { key: 'assignments', en: 'Assignments', ar: 'التكليفات' },
      { key: 'tasks', en: 'Tasks', ar: 'المهام' },
      { key: 'timesheets', en: 'Timesheets', ar: 'سجلات الساعات' },
      { key: 'documents', en: 'Documents', ar: 'المستندات' },
    ],
  },
  {
    key: 'finance',
    title: { en: 'Finance', ar: 'المالية' },
    items: [
      { key: 'invoices', en: 'Invoices', ar: 'الفواتير' },
      { key: 'payments', en: 'Payments', ar: 'المدفوعات' },
      { key: 'expenses', en: 'Expenses', ar: 'المصروفات' },
      { key: 'expense-categories', en: 'Expense Categories', ar: 'فئات المصروفات' },
    ],
  },
  {
    key: 'insights',
    title: { en: 'Insights', ar: 'التحليلات' },
    items: [
      { key: 'accounting', en: 'Accounting', ar: 'المحاسبة' },
      { key: 'reports', en: 'Reports', ar: 'التقارير' },
      { key: 'ai', en: 'AI Analysis', ar: 'التحليل الذكي' },
      { key: 'jobs', en: 'Background Jobs', ar: 'المهام الخلفية' },
      { key: 'audit-logs', en: 'Audit Logs', ar: 'سجلات التدقيق' },
    ],
  },
  {
    key: 'admin',
    title: { en: 'Administration', ar: 'الإدارة' },
    items: [
      { key: 'employees', en: 'Employees', ar: 'الموظفون' },
      { key: 'departments', en: 'Departments', ar: 'الأقسام' },
      { key: 'users', en: 'Users & Roles', ar: 'المستخدمون والأدوار' },
      { key: 'notifications', en: 'Notifications', ar: 'الإشعارات' },
    ],
  },
];

