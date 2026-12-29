interface CustomerFreightPriceOption {
    Value: string;
    Text: string;
}

interface CustomerFreightPriceOptions {
    Customers: { Type: string; CustCode: string; CustName: string }[];
    Suppliers: CustomerFreightPriceOption[];
    JobTypes: CustomerFreightPriceOption[];
    BillingTypes: CustomerFreightPriceOption[];
    WeightRoundings: CustomerFreightPriceOption[];
    WeightDecimals: number[];
    Areas: CustomerFreightPriceOption[];
}

interface CustomerFreightPriceDetail {
    Area: string | null;
    WeightFrom?: number;
    WeightTo?: number;
    ExtraWeightFrom?: number;
    BaseFee?: number;
    ExtraWeightUnit?: number;
    ExtraFee?: number;
}

interface CustomerFreightPriceForm {
    Id: number | null;
    CustType: string;
    CustCode: string | null;
    Supplier: string | null;
    JobType: string | null;
    BillingType: string | null;
    WeightRounding: string | null;
    WeightDecimals: number | null;
    StartDate: Date | null;
    EndDate: Date | null;
}

interface CustomerFreightPriceRow {
    Id: number;
    CustType: string;
    CustCode: string;
    CustName: string;
    Supplier: string;
    SupplierName: string;
    JobType: string;
    JobTypeName: string;
    BillingType: string;
    WeightRounding: string;
    WeightDecimals: number;
    StartDate: string;
    EndDate: string;
    ServiceFeeRate: number | null;
    CodFee: CustomerCodFee | null;
    FeePerContainer: number | null;
    /** 只有修改視窗會載入，清單查詢時為 null。 */
    Details: CustomerFreightPriceDetail[] | null;
}

/** 依客戶設定、有起迄日期的費用。 */
interface CustomerFee {
    Id: number;
    StartDate: string;
    EndDate: string;
    IsCurrent: boolean;
}

interface CustomerServiceFee extends CustomerFee {
    Rate: number;
}

/** 代收貨款 BaseAmount 元內 BaseFee 元，每加 ExtraAmount 元另加 ExtraFee 元。 */
interface CustomerCodFee extends CustomerFee {
    BaseAmount: number;
    BaseFee: number;
    ExtraAmount: number;
    ExtraFee: number;
}

interface CustomerContainerFee extends CustomerFee {
    FeePerContainer: number;
}

interface CustomerFeeForm {
    Id: number | null;
    StartDate: Date | null;
    EndDate: Date | null;
    Rate?: number | null;
    BaseAmount?: number | null;
    BaseFee?: number | null;
    ExtraAmount?: number | null;
    ExtraFee?: number | null;
    FeePerContainer?: number | null;
}

/** 費用彈窗的資料與操作；各項依客戶設定的費用共用。 */
interface CustomerFeeModal<T extends CustomerFee> {
    row: CustomerFreightPriceRow | null;
    fees: T[];
    form: CustomerFeeForm;
    loading: boolean;
    saving: boolean;
    open: (row: CustomerFreightPriceRow) => void;
    save: () => void;
    edit: (fee: T) => void;
    cancel: () => void;
    remove: (fee: T) => void;
}

interface CustomerFeeModalSettings<T extends CustomerFee> {
    /** 費用名稱，用於訊息。 */
    Name: string;
    ModalId: string;
    ListAction: string;
    SaveAction: string;
    DeleteAction: string;
    /** 日期以外的輸入欄位。 */
    Fields: string[];
    /** 檢查日期以外的欄位，回傳錯誤訊息；正確時為空字串。 */
    validate: (form: CustomerFeeForm) => string;
    /** 費用內容的說明，用於刪除確認。 */
    describe: (fee: T) => string;
    /** 更新清單一列今天適用的費用，沒有時為 null。 */
    showCurrent: (row: CustomerFreightPriceRow, current: T | null) => void;
}

/** 後端回傳的可複製資料。 */
interface CustomerCopySource {
    Prices: CustomerFreightPriceRow[];
    ServiceFees: CustomerServiceFee[];
    CodFees: CustomerCodFee[];
    ContainerFees: CustomerContainerFee[];
}

/** 複製彈窗中可勾選的一筆資料。 */
interface CustomerCopyItem {
    /** 送到後端的識別碼欄位名稱。 */
    IdsField: string;
    Id: number;
    Name: string;
    Content: string;
    StartDate: string;
    EndDate: string;
    Selected: boolean;
}

/** 複製彈窗中可勾選的客戶。 */
interface CustomerCopyCustomer {
    Type: string;
    CustCode: string;
    CustName: string;
    Selected: boolean;
}

interface CustomerCopyResult {
    CopiedCount: number;
    Skipped: { CustCode: string; CustName: string; Content: string; Period: string; ExistingPeriod: string }[];
}

interface CustomerCopyModal {
    row: CustomerFreightPriceRow | null;
    items: CustomerCopyItem[];
    /** 全部客戶，不含來源客戶。 */
    customers: CustomerCopyCustomer[];
    /** 符合類型與關鍵字的客戶。 */
    visibleCustomers: CustomerCopyCustomer[];
    custType: string;
    keyword: string;
    /** 有資料沒有複製時的結果，畫面改為顯示清單。 */
    result: CustomerCopyResult | null;
    loading: boolean;
    saving: boolean;
    open: (row: CustomerFreightPriceRow) => void;
    filterCustomers: () => void;
    getSelected: <T extends { Selected: boolean }>(list: T[]) => T[];
    getSelectedCodes: () => string;
    isAllSelected: (list: { Selected: boolean }[]) => boolean;
    toggleAll: (list: { Selected: boolean }[]) => void;
    save: () => void;
}

interface CustomerFreightPriceScope extends ng.IScope {
    options: CustomerFreightPriceOptions;
    searchForm: { CustType: string; CustCode: string | null; Supplier: string | null; JobType: string | null };
    dateOptions: { formatYear: string; minDate: Date; maxDate: Date; startingDay: number; showWeeks: boolean };
    datePopups: { [name: string]: boolean };
    rows: CustomerFreightPriceRow[];
    page: number;
    pageSize: string;
    loading: boolean;
    isSearched: boolean;
    deleting: boolean;
    serviceFee: CustomerFeeModal<CustomerServiceFee>;
    codFee: CustomerFeeModal<CustomerCodFee>;
    containerFee: CustomerFeeModal<CustomerContainerFee>;
    copyModal: CustomerCopyModal;
    modal: {
        form: CustomerFreightPriceForm;
        details: CustomerFreightPriceDetail[];
        detail: CustomerFreightPriceDetail;
        editing: CustomerFreightPriceDetail | null;
        loading: boolean;
        saving: boolean;
    };
    init: () => void;
    search: () => void;
    clearSearch: () => void;
    parsePageSize: () => number;
    getTotalPages: () => number;
    getPages: () => number[];
    getRecordsInfo: () => string;
    changePage: (page: number) => void;
    openCreateModal: () => void;
    openEditModal: (id: number) => void;
    deletePrice: (row: CustomerFreightPriceRow) => void;
    getAreaName: (area: string | null) => string;
    getWeightFrom: () => number | null;
    arrangeDetails: () => void;
    saveDetail: () => void;
    editDetail: (detail: CustomerFreightPriceDetail) => void;
    removeDetail: (detail: CustomerFreightPriceDetail) => void;
    cancelDetail: () => void;
    save: () => void;
    describeCodFee: (fee: CustomerCodFee) => string;
}

mainApp.controller('CustomerFreightPriceController', ['$scope', '$http', function (
    $scope: CustomerFreightPriceScope, $http: ng.IHttpService
) {
    const controller = 'CustomerFreightPrice';
    const numberFields = [
        { Field: 'WeightTo', Text: '重量段止' },
        { Field: 'ExtraWeightFrom', Text: '續重起' },
        { Field: 'BaseFee', Text: '基本運費' },
        { Field: 'ExtraWeightUnit', Text: '續重KG' },
        { Field: 'ExtraFee', Text: '加價' }
    ];
    const requiredFields = [
        { Field: 'CustType', Text: '客戶類型' },
        { Field: 'CustCode', Text: '客戶' },
        { Field: 'Supplier', Text: '供應商名稱' },
        { Field: 'JobType', Text: '作業類型' },
        { Field: 'BillingType', Text: '計費類型' },
        { Field: 'WeightRounding', Text: '重量進位方式' },
        { Field: 'WeightDecimals', Text: '重量小數位數' },
        { Field: 'StartDate', Text: '運價開始日期' },
        { Field: 'EndDate', Text: '運價結束日期' }
    ];
    const codFeeFields = [
        { Field: 'BaseAmount', Text: '代收貨款金額' },
        { Field: 'BaseFee', Text: '手續費' },
        { Field: 'ExtraAmount', Text: '每加金額' },
        { Field: 'ExtraFee', Text: '另加金額' }
    ];

    /** 顯示錯誤訊息視窗。 */
    function showError(message: string): void {
        swal({ title: message, icon: 'error' });
    }

    /** 日期轉成後端使用的 yyyy-MM-dd，沒有日期時為 null。 */
    function formatDate(date: Date | null): string | null {
        return date ? moment(date).format('YYYY-MM-DD') : null;
    }

    /** 後端的 yyyy-MM-dd 轉成日期選擇器使用的日期。 */
    function parseDate(date: string): Date {
        return moment(date, 'YYYY-MM-DD').toDate();
    }

    /** 是否已輸入數字；輸入框空白或內容不正確時不是數字。 */
    function hasNumber(value: number | undefined | null): boolean {
        return typeof value === 'number';
    }

    /** 只有一個選項時直接帶入。 */
    function onlyOption(options: CustomerFreightPriceOption[]): string | null {
        return options.length === 1 ? options[0].Value : null;
    }

    /** 將新增／修改彈窗還原成空白。 */
    function resetModal(): void {
        $scope.datePopups = {};
        $scope.modal = {
            form: {
                Id: null, CustType: '', CustCode: null, Supplier: null, JobType: null, BillingType: null,
                WeightRounding: null, WeightDecimals: null, StartDate: null, EndDate: null
            },
            details: [],
            detail: { Area: null },
            editing: null,
            loading: false,
            saving: false
        };
    }

    /** 最小重量單位，也是第一段的重量段起；規則與後端 CustomerFreightPriceRules.BuildDetails 相同。 */
    function nextWeight(previous: number): number {
        const decimals = $scope.modal.form.WeightDecimals;
        return Number((previous + Math.pow(10, -decimals)).toFixed(decimals));
    }

    /** 檢查輸入中的明細，回傳錯誤訊息；正確時為空字串。 */
    function validateDetail(): string {
        const detail = $scope.modal.detail;
        if (!hasNumber($scope.modal.form.WeightDecimals)) {
            return '請先選擇重量小數位數';
        }

        const missing = numberFields.filter(function (item) { return !hasNumber(detail[item.Field]); })[0];
        if (missing) {
            return missing.Text + '請輸入 0 以上的數字';
        }

        if (detail.WeightTo <= 0) {
            return '重量段止必須大於 0';
        }

        if (Number(detail.WeightTo.toFixed($scope.modal.form.WeightDecimals)) !== detail.WeightTo) {
            return '重量段止的小數位數不可超過重量小數位數';
        }

        if (detail.ExtraFee > 0 && detail.ExtraWeightUnit === 0) {
            return '有加價時，續重KG 必須大於 0';
        }

        const duplicated = $scope.modal.details.some(function (item) {
            return item !== $scope.modal.editing && item.Area === detail.Area && item.WeightTo === detail.WeightTo;
        });
        return duplicated ? '同地區已有相同的重量段止' : '';
    }

    /** 儲存前檢查運價主檔與明細，回傳錯誤訊息；正確時為空字串。 */
    function validateForm(): string {
        const form = $scope.modal.form;
        const missing = requiredFields.filter(function (item) { return form[item.Field] === null || form[item.Field] === ''; })[0];
        if (missing) {
            return '請選擇' + missing.Text;
        }

        if (formatDate(form.EndDate) < formatDate(form.StartDate)) {
            return '運價結束日期不可早於運價開始日期';
        }

        if ($scope.modal.editing) {
            return '明細修改中，請先按「更新明細」或「取消修改明細」';
        }

        if (numberFields.some(function (item) { return hasNumber($scope.modal.detail[item.Field]); })) {
            return '輸入中的明細尚未加入，請先按「新增明細」或清空';
        }

        return $scope.modal.details.length ? '' : '請至少新增一筆運價明細';
    }

    /** 檢查代收手續費的金額，回傳錯誤訊息；正確時為空字串。 */
    function validateCodFee(form: CustomerFeeForm): string {
        const missing = codFeeFields.filter(function (item) { return !hasNumber(form[item.Field]); })[0];
        if (missing) {
            return missing.Text + '請輸入 0 以上的數字';
        }

        if (form.BaseAmount <= 0) {
            return '代收貨款金額必須大於 0';
        }

        return form.ExtraFee > 0 && form.ExtraAmount === 0 ? '有另加金額時，每加金額必須大於 0' : '';
    }

    /** 金額加上千分位。 */
    function formatAmount(value: number): string {
        return value.toLocaleString('en-US');
    }

    /** 作業服務費的說明。 */
    function describeServiceFee(fee: CustomerServiceFee): string {
        return fee.Rate + '%';
    }

    /** 櫃務費的說明。 */
    function describeContainerFee(fee: CustomerContainerFee): string {
        return `每櫃 ${formatAmount(fee.FeePerContainer)} 元`;
    }

    /** 代收手續費的完整說明。 */
    function describeCodFee(fee: CustomerCodFee): string {
        const extra = fee.ExtraFee > 0 ? `每加 ${formatAmount(fee.ExtraAmount)} 元另加 ${formatAmount(fee.ExtraFee)} 元` : '超過不另加';
        return `${formatAmount(fee.BaseAmount)} 元內 ${formatAmount(fee.BaseFee)} 元，${extra}`;
    }

    /** 建立費用彈窗：依客戶列出全部紀錄，並新增、修改、刪除。 */
    function createFeeModal<T extends CustomerFee>(settings: CustomerFeeModalSettings<T>): CustomerFeeModal<T> {
        const modal: CustomerFeeModal<T> = {
            row: null,
            fees: [],
            form: { Id: null, StartDate: null, EndDate: null },
            loading: false,
            saving: false,
            open: function (row): void {
                modal.row = row;
                modal.fees = [];
                modal.cancel();
                load();
                $(settings.ModalId).modal('show');
            },
            edit: function (fee): void {
                modal.form = angular.extend({
                    Id: fee.Id, StartDate: parseDate(fee.StartDate), EndDate: parseDate(fee.EndDate)
                }, pickFields(fee));
            },
            cancel: function (): void {
                // 清單由新到舊，開始日期帶入最後一段結束的隔天。
                const latest = modal.fees[0];
                const nextDate = latest ? moment(latest.EndDate, 'YYYY-MM-DD').add(1, 'days').toDate() : null;
                modal.form = angular.extend({
                    Id: null, StartDate: nextDate && nextDate <= $scope.dateOptions.maxDate ? nextDate : null, EndDate: null
                }, pickFields(null));
            },
            save: function (): void {
                const form = modal.form;
                const message = validatePeriod(form) || settings.validate(form);
                if (message) {
                    showError(message);
                    return;
                }

                post(settings.SaveAction, angular.extend({
                    Id: form.Id,
                    CustType: modal.row.CustType,
                    CustCode: modal.row.CustCode,
                    StartDate: formatDate(form.StartDate),
                    EndDate: formatDate(form.EndDate)
                }, pickFields(form)), '儲存');
            },
            remove: function (fee): void {
                swal({
                    title: `確定要刪除這筆${settings.Name}嗎？`,
                    text: `${settings.describe(fee)}\n${fee.StartDate} ~ ${fee.EndDate}\n刪除後無法復原。`,
                    icon: 'warning',
                    buttons: ['取消', '刪除'],
                    dangerMode: true
                }).then(function (confirmed: boolean): void {
                    if (confirmed) {
                        post(settings.DeleteAction, { id: fee.Id }, '刪除');
                    }
                });
            }
        };

        /** 取出日期以外的輸入欄位；沒有來源時全部為 null，讓輸入框清空。 */
        function pickFields(source: object | null): object {
            const values = {};
            settings.Fields.forEach(function (field) { values[field] = source ? source[field] : null; });
            return values;
        }

        /** 檢查起迄日期，回傳錯誤訊息；正確時為空字串。 */
        function validatePeriod(form: CustomerFeeForm): string {
            if (!form.StartDate || !form.EndDate) {
                return form.StartDate ? '請選擇運價結束日期' : '請選擇運價開始日期';
            }

            return formatDate(form.EndDate) < formatDate(form.StartDate) ? '運價結束日期不可早於運價開始日期' : '';
        }

        /** 儲存或刪除，成功後重新載入清單。 */
        function post(action: string, data: object, actionName: string): void {
            modal.saving = true;
            $http.post<ApiResponse>(Router.action(controller, action), data).then(function (response) {
                if (response.data.status !== 'success') {
                    showError(response.data.msg || `${actionName}失敗`);
                    return;
                }

                swal({ title: response.data.msg || `${actionName}成功`, icon: 'success' });
                load();
            }).catch(function () {
                showError(`${actionName}失敗，請稍後再試`);
            }).finally(function () {
                modal.saving = false;
            });
        }

        /** 載入客戶的全部紀錄，並更新清單上同客戶今天適用的費用。 */
        function load(): void {
            const row = modal.row;
            modal.loading = true;
            $http.get<ApiResponse<T[]>>(Router.action(controller, settings.ListAction), {
                params: { custType: row.CustType, custCode: row.CustCode }
            }).then(function (response) {
                if (response.data.status !== 'success') {
                    showError(response.data.msg || `載入${settings.Name}失敗`);
                    return;
                }

                // 載入期間已改開其他客戶時，不可蓋掉畫面。
                if (modal.row !== row) {
                    return;
                }

                modal.fees = response.data.ReturnObject || [];
                modal.cancel();
                const current = modal.fees.filter(function (item) { return item.IsCurrent; })[0] || null;
                $scope.rows.forEach(function (item) {
                    if (item.CustType === row.CustType && item.CustCode === row.CustCode) {
                        settings.showCurrent(item, current);
                    }
                });
            }).catch(function () {
                showError(`載入${settings.Name}失敗，請稍後再試`);
            }).finally(function () {
                modal.loading = false;
            });
        }

        return modal;
    }

    /** 建立複製彈窗：將一個客戶的運價與費用複製給其他客戶。 */
    function createCopyModal(): CustomerCopyModal {
        const modal: CustomerCopyModal = {
            row: null,
            items: [],
            customers: [],
            visibleCustomers: [],
            custType: '',
            keyword: '',
            result: null,
            loading: false,
            saving: false,
            open: function (row): void {
                modal.row = row;
                modal.items = [];
                modal.customers = $scope.options.Customers.filter(function (item) {
                    return item.Type !== row.CustType || item.CustCode !== row.CustCode;
                }).map(function (item) {
                    return { Type: item.Type, CustCode: item.CustCode, CustName: item.CustName, Selected: false };
                });
                modal.custType = row.CustType;
                modal.keyword = '';
                modal.result = null;
                modal.filterCustomers();
                load();
                $('#customerCopyModal').modal('show');
            },
            filterCustomers: function (): void {
                const keyword = modal.keyword.trim().toUpperCase();
                modal.visibleCustomers = modal.customers.filter(function (item) {
                    return item.Type === modal.custType && `${item.CustCode} ${item.CustName}`.toUpperCase().indexOf(keyword) >= 0;
                });
            },
            getSelected: function <T extends { Selected: boolean }>(list: T[]): T[] {
                return list.filter(function (item) { return item.Selected; });
            },
            getSelectedCodes: function (): string {
                return modal.getSelected(modal.customers).map(function (item) { return item.CustCode; }).join('、');
            },
            isAllSelected: function (list): boolean {
                return list.length > 0 && list.every(function (item) { return item.Selected; });
            },
            toggleAll: function (list): void {
                const selected = !modal.isAllSelected(list);
                list.forEach(function (item) { item.Selected = selected; });
            },
            save: function (): void {
                const items = modal.getSelected(modal.items);
                const customers = modal.getSelected(modal.customers);
                if (!items.length || !customers.length) {
                    showError(items.length ? '請選擇要複製到的客戶' : '請選擇要複製的資料');
                    return;
                }

                const request = {
                    PriceIds: [], ServiceFeeIds: [], CodFeeIds: [], ContainerFeeIds: [],
                    Targets: customers.map(function (item) { return { CustType: item.Type, CustCode: item.CustCode }; })
                };
                items.forEach(function (item) { request[item.IdsField].push(item.Id); });
                modal.saving = true;
                $http.post<ApiResponse<CustomerCopyResult>>(Router.action(controller, 'CopyToCustomers'), request).then(function (response) {
                    if (response.data.status !== 'success') {
                        showError(response.data.msg || '複製失敗');
                        return;
                    }

                    const result = response.data.ReturnObject;
                    $scope.search();
                    if (result.Skipped.length) {
                        modal.result = result;
                        return;
                    }

                    swal({ title: `已複製 ${result.CopiedCount} 筆給 ${customers.length} 個客戶`, icon: 'success' });
                    $('#customerCopyModal').modal('hide');
                }).catch(function () {
                    showError('複製失敗，請稍後再試');
                }).finally(function () {
                    modal.saving = false;
                });
            }
        };

        /** 轉成可勾選的資料；已過期的預設不勾選。 */
        function toItems<T extends CustomerFee>(idsField: string, name: string, list: T[], describe: (item: T) => string): CustomerCopyItem[] {
            const today = formatDate(new Date());
            return list.map(function (item) {
                return {
                    IdsField: idsField, Id: item.Id, Name: name, Content: describe(item),
                    StartDate: item.StartDate, EndDate: item.EndDate, Selected: item.EndDate >= today
                };
            });
        }

        /** 載入來源客戶的運價與費用。 */
        function load(): void {
            const row = modal.row;
            modal.loading = true;
            $http.get<ApiResponse<CustomerCopySource>>(Router.action(controller, 'GetCopySource'), {
                params: { custType: row.CustType, custCode: row.CustCode }
            }).then(function (response) {
                if (response.data.status !== 'success') {
                    showError(response.data.msg || '載入要複製的資料失敗');
                    return;
                }

                // 載入期間已改開其他客戶時，不可蓋掉畫面。
                if (modal.row !== row) {
                    return;
                }

                const source = response.data.ReturnObject;
                modal.items = toItems('PriceIds', '運價', source.Prices as any[], function (item) { return `${item.SupplierName}／${item.JobTypeName}`; })
                    .concat(toItems('ServiceFeeIds', '作業服務費', source.ServiceFees, describeServiceFee))
                    .concat(toItems('CodFeeIds', '代收手續費', source.CodFees, describeCodFee))
                    .concat(toItems('ContainerFeeIds', '櫃務費', source.ContainerFees, describeContainerFee));
            }).catch(function () {
                showError('載入要複製的資料失敗，請稍後再試');
            }).finally(function () {
                modal.loading = false;
            });
        }

        return modal;
    }

    $scope.dateOptions = {
        formatYear: 'yyyy',
        maxDate: new Date(2099, 11, 31),
        minDate: new Date(2000, 0, 1),
        startingDay: 0,
        showWeeks: false
    };
    $scope.rows = [];
    $scope.page = 1;
    $scope.pageSize = '10';
    $scope.isSearched = false;
    $scope.deleting = false;
    $scope.serviceFee = createFeeModal<CustomerServiceFee>({
        Name: '作業服務費',
        ModalId: '#customerServiceFeeModal',
        ListAction: 'GetServiceFees',
        SaveAction: 'SaveServiceFee',
        DeleteAction: 'DeleteServiceFee',
        Fields: ['Rate'],
        validate: function (form) {
            return hasNumber(form.Rate) && form.Rate <= 100 ? '' : '作業服務費 % 請輸入 0 到 100 的數字';
        },
        describe: describeServiceFee,
        showCurrent: function (row, current) { row.ServiceFeeRate = current ? current.Rate : null; }
    });
    $scope.codFee = createFeeModal<CustomerCodFee>({
        Name: '代收手續費',
        ModalId: '#customerCodFeeModal',
        ListAction: 'GetCodFees',
        SaveAction: 'SaveCodFee',
        DeleteAction: 'DeleteCodFee',
        Fields: codFeeFields.map(function (item) { return item.Field; }),
        validate: validateCodFee,
        describe: describeCodFee,
        showCurrent: function (row, current) { row.CodFee = current; }
    });
    $scope.containerFee = createFeeModal<CustomerContainerFee>({
        Name: '櫃務費',
        ModalId: '#customerContainerFeeModal',
        ListAction: 'GetContainerFees',
        SaveAction: 'SaveContainerFee',
        DeleteAction: 'DeleteContainerFee',
        Fields: ['FeePerContainer'],
        validate: function (form) { return hasNumber(form.FeePerContainer) ? '' : '每櫃金額請輸入 0 以上的數字'; },
        describe: describeContainerFee,
        showCurrent: function (row, current) { row.FeePerContainer = current ? current.FeePerContainer : null; }
    });
    $scope.copyModal = createCopyModal();
    $scope.describeCodFee = describeCodFee;
    resetModal();

    $scope.init = function (): void {
        $http.get<ApiResponse<CustomerFreightPriceOptions>>(Router.action(controller, 'GetOptions')).then(function (response) {
            if (response.data.status !== 'success') {
                showError(response.data.msg || '載入選項失敗');
                return;
            }

            $scope.options = response.data.ReturnObject;
        }).catch(function () {
            showError('載入選項失敗，請重新整理頁面');
        });
        $scope.clearSearch();
    };

    $scope.clearSearch = function (): void {
        $scope.searchForm = { CustType: '', CustCode: null, Supplier: null, JobType: null };
        $scope.search();
    };

    $scope.search = function (): void {
        const form = $scope.searchForm;
        $scope.loading = true;
        $http.post<ApiResponse<CustomerFreightPriceRow[]>>(Router.action(controller, 'Search'), {
            CustType: form.CustType,
            CustCode: form.CustCode,
            Supplier: form.Supplier,
            JobType: form.JobType
        }).then(function (response) {
            if (response.data.status !== 'success') {
                showError(response.data.msg || '查詢失敗');
                return;
            }

            $scope.rows = response.data.ReturnObject || [];
            $scope.page = 1;
            $scope.isSearched = true;
        }).catch(function () {
            showError('查詢失敗，請稍後再試');
        }).finally(function () {
            $scope.loading = false;
        });
    };

    $scope.parsePageSize = function (): number {
        return parseInt($scope.pageSize, 10);
    };

    $scope.getTotalPages = function (): number {
        return Math.max(1, Math.ceil($scope.rows.length / $scope.parsePageSize()));
    };

    $scope.getPages = function (): number[] {
        const pages: number[] = [];
        for (let page = Math.max(1, $scope.page - 2); page <= Math.min($scope.getTotalPages(), $scope.page + 2); page++) {
            pages.push(page);
        }

        return pages;
    };

    $scope.getRecordsInfo = function (): string {
        const total = $scope.rows.length;
        const size = $scope.parsePageSize();
        return total === 0 ? '共 0 筆' : `顯示第 ${($scope.page - 1) * size + 1} 至 ${Math.min($scope.page * size, total)} 筆，共 ${total} 筆`;
    };

    $scope.changePage = function (page): void {
        $scope.page = Math.min(Math.max(1, page), $scope.getTotalPages());
    };

    $scope.openCreateModal = function (): void {
        resetModal();
        $scope.modal.form.Supplier = onlyOption($scope.options.Suppliers);
        $scope.modal.form.BillingType = onlyOption($scope.options.BillingTypes);
        $('#customerFreightPriceModal').modal('show');
    };

    $scope.openEditModal = function (id): void {
        resetModal();
        $scope.modal.loading = true;
        $http.get<ApiResponse<CustomerFreightPriceRow>>(Router.action(controller, 'GetDetail'), { params: { id: id } }).then(function (response) {
            const price = response.data.ReturnObject;
            if (response.data.status !== 'success' || !price) {
                showError(response.data.msg || '載入客戶運價失敗');
                return;
            }

            $scope.modal.form = {
                Id: price.Id,
                CustType: price.CustType,
                CustCode: price.CustCode,
                Supplier: price.Supplier,
                JobType: price.JobType,
                BillingType: price.BillingType,
                WeightRounding: price.WeightRounding,
                WeightDecimals: price.WeightDecimals,
                StartDate: parseDate(price.StartDate),
                EndDate: parseDate(price.EndDate)
            };
            $scope.modal.details = price.Details;
            $('#customerFreightPriceModal').modal('show');
        }).catch(function () {
            showError('載入客戶運價失敗，請稍後再試');
        }).finally(function () {
            $scope.modal.loading = false;
        });
    };

    $scope.deletePrice = function (row): void {
        swal({
            title: `確定要刪除運價編號 ${row.Id} 嗎？`,
            text: `${row.CustCode} ${row.CustName}／${row.SupplierName}／${row.JobTypeName}\n${row.StartDate} ~ ${row.EndDate}\n運價明細會一起刪除，刪除後無法復原。`,
            icon: 'warning',
            buttons: ['取消', '刪除'],
            dangerMode: true
        }).then(function (confirmed: boolean): void {
            if (!confirmed) {
                return;
            }

            $scope.deleting = true;
            $http.post<ApiResponse>(Router.action(controller, 'Delete'), { id: row.Id }).then(function (response) {
                if (response.data.status !== 'success') {
                    showError(response.data.msg || '刪除失敗');
                    return;
                }

                swal({ title: response.data.msg || '刪除成功', icon: 'success' });
                // 留在目前頁；最後一頁刪完時回到前一頁。
                $scope.rows.splice($scope.rows.indexOf(row), 1);
                $scope.changePage($scope.page);
            }).catch(function () {
                showError('刪除失敗，請稍後再試');
            }).finally(function () {
                $scope.deleting = false;
            });
        });
    };

    $scope.getAreaName = function (area): string {
        const option = area && $scope.options.Areas.filter(function (item) { return item.Value === area; })[0];
        return option ? option.Text : '';
    };

    $scope.getWeightFrom = function (): number | null {
        const detail = $scope.modal.detail;
        if (!hasNumber($scope.modal.form.WeightDecimals)) {
            return null;
        }

        // 輸入的重量段止介於既有的重量段之間時，插入對應的位置。
        const previous = $scope.modal.details.filter(function (item) {
            return item !== $scope.modal.editing && item.Area === detail.Area &&
                (!hasNumber(detail.WeightTo) || item.WeightTo < detail.WeightTo);
        }).map(function (item) { return item.WeightTo; });
        return nextWeight(Math.max.apply(null, [0].concat(previous)));
    };

    $scope.arrangeDetails = function (): void {
        const areas = $scope.options.Areas.map(function (item) { return item.Value; });
        $scope.modal.details.sort(function (left, right) {
            return areas.indexOf(left.Area) - areas.indexOf(right.Area) || left.WeightTo - right.WeightTo;
        });
        if (!hasNumber($scope.modal.form.WeightDecimals)) {
            return;
        }

        $scope.modal.details.forEach(function (detail, index) {
            const previous = $scope.modal.details[index - 1];
            detail.WeightFrom = nextWeight(previous && previous.Area === detail.Area ? previous.WeightTo : 0);
        });
    };

    $scope.saveDetail = function (): void {
        const message = validateDetail();
        if (message) {
            showError(message);
            return;
        }

        if ($scope.modal.editing) {
            angular.extend($scope.modal.editing, $scope.modal.detail);
        } else {
            $scope.modal.details.push($scope.modal.detail);
        }

        const area = $scope.modal.detail.Area;
        $scope.cancelDetail();
        // 保留地區，方便連續輸入同地區的下一段。
        $scope.modal.detail.Area = area;
        $scope.arrangeDetails();
    };

    $scope.editDetail = function (detail): void {
        $scope.modal.editing = detail;
        $scope.modal.detail = {
            Area: detail.Area,
            WeightTo: detail.WeightTo,
            ExtraWeightFrom: detail.ExtraWeightFrom,
            BaseFee: detail.BaseFee,
            ExtraWeightUnit: detail.ExtraWeightUnit,
            ExtraFee: detail.ExtraFee
        };
    };

    $scope.removeDetail = function (detail): void {
        if ($scope.modal.editing === detail) {
            $scope.cancelDetail();
        }

        $scope.modal.details.splice($scope.modal.details.indexOf(detail), 1);
        $scope.arrangeDetails();
    };

    $scope.cancelDetail = function (): void {
        $scope.modal.editing = null;
        $scope.modal.detail = { Area: null };
    };

    $scope.save = function (): void {
        const message = validateForm();
        if (message) {
            showError(message);
            return;
        }

        const form = $scope.modal.form;
        const request = angular.extend({}, form, {
            StartDate: formatDate(form.StartDate),
            EndDate: formatDate(form.EndDate),
            Details: $scope.modal.details.map(function (detail) {
                return {
                    Area: detail.Area,
                    WeightTo: detail.WeightTo,
                    ExtraWeightFrom: detail.ExtraWeightFrom,
                    BaseFee: detail.BaseFee,
                    ExtraWeightUnit: detail.ExtraWeightUnit,
                    ExtraFee: detail.ExtraFee
                };
            })
        });
        $scope.modal.saving = true;
        $http.post<ApiResponse>(Router.action(controller, 'Save'), request).then(function (response) {
            if (response.data.status !== 'success') {
                showError(response.data.msg || '儲存失敗');
                return;
            }

            swal({ title: response.data.msg || '儲存成功', icon: 'success' });
            $('#customerFreightPriceModal').modal('hide');
            $scope.search();
        }).catch(function () {
            showError('儲存失敗，請稍後再試');
        }).finally(function () {
            $scope.modal.saving = false;
        });
    };
}]);
