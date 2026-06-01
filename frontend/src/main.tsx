import React from "react";
import ReactDOM from "react-dom/client";
import { Loader2, Pencil, Search, Trash2, X } from "lucide-react";
import wexLogo from "./assets/wex-logo.png";
import "./styles.css";

type Purchase = {
  id: string;
  description: string;
  transactionDate: string;
  usdAmount: number;
};

type ConvertedPurchase = Purchase & {
  country: string;
  currency: string;
  exchangeRate: number;
  exchangeRateDate: string;
  convertedAmount: number;
};

type TreasuryCountry = {
  country: string;
  currency: string;
};

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5088";
const searchResultsPageSize = 3;
const convertedResultsPageSize = 3;

function formatDateInputValue(date: Date) {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function formatAmountInputValue(value: string) {
  const amountValue = Number(value);
  return Number.isFinite(amountValue) && amountValue > 0 ? amountValue.toFixed(2) : value;
}

function App() {
  const today = React.useMemo(() => formatDateInputValue(new Date()), []);
  const transactionDateRef = React.useRef<HTMLInputElement>(null);
  const purchaseSearchDateRef = React.useRef<HTMLInputElement>(null);
  const [description, setDescription] = React.useState("");
  const [transactionDate, setTransactionDate] = React.useState("");
  const [amount, setAmount] = React.useState("");
  const [country, setCountry] = React.useState("");
  const [countrySearch, setCountrySearch] = React.useState("");
  const [countries, setCountries] = React.useState<TreasuryCountry[]>([]);
  const [isCountryListOpen, setIsCountryListOpen] = React.useState(false);
  const [purchaseSearchDescription, setPurchaseSearchDescription] = React.useState("");
  const [purchaseSearchDate, setPurchaseSearchDate] = React.useState("");
  const [purchaseSearchResults, setPurchaseSearchResults] = React.useState<Purchase[]>([]);
  const [selectedPurchases, setSelectedPurchases] = React.useState<Purchase[]>([]);
  const [convertedPurchases, setConvertedPurchases] = React.useState<ConvertedPurchase[]>([]);
  const [searchResultsPage, setSearchResultsPage] = React.useState(1);
  const [convertedResultsPage, setConvertedResultsPage] = React.useState(1);
  const [isSearchResultsOpen, setIsSearchResultsOpen] = React.useState(false);
  const [storeSuccess, setStoreSuccess] = React.useState("");
  const [storeError, setStoreError] = React.useState("");
  const [searchFeedback, setSearchFeedback] = React.useState("");
  const [convertError, setConvertError] = React.useState("");
  const [editingPurchase, setEditingPurchase] = React.useState<Purchase | null>(null);
  const [editDescription, setEditDescription] = React.useState("");
  const [editTransactionDate, setEditTransactionDate] = React.useState("");
  const [editAmount, setEditAmount] = React.useState("");
  const [editError, setEditError] = React.useState("");
  const [purchasePendingDelete, setPurchasePendingDelete] = React.useState<Purchase | null>(null);
  const [deleteError, setDeleteError] = React.useState("");
  const [isSaving, setIsSaving] = React.useState(false);
  const [isSearchingPurchases, setIsSearchingPurchases] = React.useState(false);
  const [isConverting, setIsConverting] = React.useState(false);
  const [isUpdating, setIsUpdating] = React.useState(false);

  React.useEffect(() => {
    if (!storeSuccess) {
      return;
    }

    const timeoutId = window.setTimeout(() => setStoreSuccess(""), 3500);
    return () => window.clearTimeout(timeoutId);
  }, [storeSuccess]);

  function clearStoreForm() {
    setDescription("");
    setTransactionDate("");
    setAmount("");
  }

  function clearSearchForm() {
    setPurchaseSearchDescription("");
    setPurchaseSearchDate("");
  }

  function clearCountryForm() {
    setCountry("");
    setCountrySearch("");
  }

  function clearConversionWorkflow() {
    clearStoreForm();
    clearSearchForm();
    clearCountryForm();
    setPurchaseSearchResults([]);
    setSelectedPurchases([]);
    setConvertedPurchases([]);
    setSearchResultsPage(1);
    setConvertedResultsPage(1);
    setIsSearchResultsOpen(false);
    setSearchFeedback("");
    setConvertError("");
  }

  function closeSearchResultsModal() {
    clearConversionWorkflow();
  }

  function openDatePicker(input: HTMLInputElement | null) {
    input?.showPicker?.();
  }

  function openEditModal(purchase: Purchase) {
    setEditingPurchase(purchase);
    setEditDescription(purchase.description);
    setEditTransactionDate(purchase.transactionDate);
    setEditAmount(purchase.usdAmount.toFixed(2));
    setEditError("");
  }

  function closeEditModal() {
    setEditingPurchase(null);
    setEditDescription("");
    setEditTransactionDate("");
    setEditAmount("");
    setEditError("");
  }

  async function updatePurchase(event: React.FormEvent) {
    event.preventDefault();
    if (!editingPurchase) {
      return;
    }

    setIsUpdating(true);
    setEditError("");

    try {
      const response = await fetch(`${apiBaseUrl}/api/purchases/${editingPurchase.id}`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          description: editDescription,
          transactionDate: editTransactionDate,
          amount: Number(editAmount)
        })
      });
      const payload = await response.json();
      if (!response.ok) {
        throw new Error(payload.detail ?? payload.title ?? "Unable to update purchase.");
      }

      const updated = payload as Purchase;
      setPurchaseSearchResults((current) => current.map((purchase) => (purchase.id === updated.id ? updated : purchase)));
      setSelectedPurchases((current) => current.map((purchase) => (purchase.id === updated.id ? updated : purchase)));
      closeEditModal();
    } catch (error) {
      setEditError(error instanceof Error ? error.message : "Unable to update purchase.");
    } finally {
      setIsUpdating(false);
    }
  }

  async function deletePurchase() {
    if (!purchasePendingDelete) {
      return;
    }

    setDeleteError("");
    const response = await fetch(`${apiBaseUrl}/api/purchases/${purchasePendingDelete.id}`, { method: "DELETE" });
    if (!response.ok) {
      setDeleteError("Unable to delete purchase.");
      return;
    }

    setPurchaseSearchResults((current) => current.filter((item) => item.id !== purchasePendingDelete.id));
    setSelectedPurchases((current) => current.filter((item) => item.id !== purchasePendingDelete.id));
    setConvertedPurchases([]);
    setPurchasePendingDelete(null);
  }

  React.useEffect(() => {
    let isMounted = true;

    async function loadCountries() {
      try {
        const response = await fetch(`${apiBaseUrl}/api/treasury/countries`);
        if (!response.ok) {
          throw new Error("Unable to load Treasury countries.");
        }

        const payload = (await response.json()) as TreasuryCountry[];
        if (isMounted) {
          setCountries(payload);
        }
      } catch {
        if (isMounted) {
          setCountries([{ country: "Canada", currency: "Dollar" }]);
        }
      }
    }

    void loadCountries();

    return () => {
      isMounted = false;
    };
  }, []);

  const filteredCountries = countries
    .filter((item) => item.country.toLowerCase().includes(countrySearch.trim().toLowerCase()))
    .slice(0, 8);
  const searchPageCount = Math.max(1, Math.ceil(purchaseSearchResults.length / searchResultsPageSize));
  const convertedPageCount = Math.max(1, Math.ceil(convertedPurchases.length / convertedResultsPageSize));
  const pagedSearchResults = purchaseSearchResults.slice(
    (searchResultsPage - 1) * searchResultsPageSize,
    searchResultsPage * searchResultsPageSize
  );
  const pagedConvertedPurchases = convertedPurchases.slice(
    (convertedResultsPage - 1) * convertedResultsPageSize,
    convertedResultsPage * convertedResultsPageSize
  );
  const isStoreFormComplete = Boolean(description.trim() && transactionDate && amount);
  const searchModalStyle = {
    "--search-result-count": pagedSearchResults.length,
    "--search-pagination-height": searchPageCount > 1 ? "48px" : "0px",
    "--country-dropdown-height": isCountryListOpen ? "266px" : "0px"
  } as React.CSSProperties;

  async function createPurchase(event: React.FormEvent) {
    event.preventDefault();
    if (!isStoreFormComplete) {
      return;
    }

    setIsSaving(true);
    setStoreError("");
    setStoreSuccess("");
    setConvertedPurchases([]);

    try {
      const response = await fetch(`${apiBaseUrl}/api/purchases`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          description,
          transactionDate,
          amount: Number(amount)
        })
      });

      const payload = await response.json();
      if (!response.ok) {
        throw new Error(payload.detail ?? payload.title ?? "Unable to store purchase.");
      }

      clearStoreForm();
      setStoreSuccess("Purchase stored successfully.");
    } catch (error) {
      setStoreError(error instanceof Error ? error.message : "Unable to store purchase.");
    } finally {
      setIsSaving(false);
    }
  }

  async function searchPurchases(event: React.FormEvent) {
    event.preventDefault();

    if (!purchaseSearchDescription.trim() && !purchaseSearchDate) {
      setSearchFeedback("Enter a description or transaction date to search purchases.");
      setPurchaseSearchResults([]);
      setSelectedPurchases([]);
      setSearchResultsPage(1);
      setIsSearchResultsOpen(false);
      return;
    }

    setIsSearchingPurchases(true);
    setSearchFeedback("");
    setConvertError("");
    setConvertedPurchases([]);
    setSelectedPurchases([]);

    try {
      const params = new URLSearchParams();
      if (purchaseSearchDescription.trim()) {
        params.set("description", purchaseSearchDescription.trim());
      }
      if (purchaseSearchDate) {
        params.set("transactionDate", purchaseSearchDate);
      }

      const response = await fetch(`${apiBaseUrl}/api/purchases/search?${params.toString()}`);
      const payload = (await response.json()) as Purchase[];
      if (!response.ok) {
        throw new Error("Unable to search purchases.");
      }

      setPurchaseSearchResults(payload);
      setSearchResultsPage(1);
      setSearchFeedback(payload.length > 0 ? "" : "No matching purchases found.");
      setIsSearchResultsOpen(payload.length > 0);
    } catch (error) {
      setSearchFeedback(error instanceof Error ? error.message : "Unable to search purchases.");
    } finally {
      setIsSearchingPurchases(false);
    }
  }

  async function convertPurchase() {
    if (selectedPurchases.length === 0) {
      setConvertError("Search for and select one or more purchases before converting.");
      return;
    }

    if (!countries.some((item) => item.country.toLowerCase() === country.toLowerCase())) {
      setConvertError("Select a Treasury country from the dropdown before converting.");
      return;
    }

    setIsConverting(true);
    setConvertError("");
    setConvertedPurchases([]);

    try {
      const converted = await Promise.all(
        selectedPurchases.map(async (purchase) => {
          const response = await fetch(
            `${apiBaseUrl}/api/purchases/${purchase.id}/conversion?country=${encodeURIComponent(country)}`
          );
          const payload = await response.json();
          if (!response.ok) {
            throw new Error(payload.detail ?? payload.title ?? `Unable to convert ${purchase.description}.`);
          }

          return payload as ConvertedPurchase;
        })
      );

      setConvertedPurchases(converted);
      setConvertedResultsPage(1);
      setIsSearchResultsOpen(false);
      clearStoreForm();
      clearSearchForm();
      clearCountryForm();
    } catch (error) {
      setConvertError(error instanceof Error ? error.message : "Unable to convert purchase.");
    } finally {
      setIsConverting(false);
    }
  }

  return (
    <main className="app-shell">
      <section className="workspace">
        <header className="topbar">
          <img className="wex-logo" src={wexLogo} alt="WEX" />
          <h1>Purchase Currency Exchange</h1>
        </header>

        <div className="panel-grid">
          <form className="panel" onSubmit={createPurchase}>
            <div className="panel-heading">
              <h2>Store Purchase</h2>
            </div>

            <label>
              <span>Description <span className="required-marker">*</span></span>
              <input
                value={description}
                maxLength={50}
                onChange={(event) => setDescription(event.target.value)}
                placeholder="Fuel purchase"
                required
              />
            </label>

            <label>
              <span>Transaction date <span className="required-marker">*</span></span>
              <input
                ref={transactionDateRef}
                type="date"
                value={transactionDate}
                max={today}
                onChange={(event) => setTransactionDate(event.target.value)}
                onClick={() => openDatePicker(transactionDateRef.current)}
                onFocus={() => openDatePicker(transactionDateRef.current)}
                required
              />
            </label>

            <label>
              <span>USD amount <span className="required-marker">*</span></span>
              <input
                type="number"
                min="0.01"
                step="any"
                value={amount}
                onChange={(event) => setAmount(event.target.value)}
                onBlur={(event) => setAmount(formatAmountInputValue(event.target.value))}
                placeholder="42.22"
                required
              />
            </label>

            {storeError && <p className="form-message form-message-error">{storeError}</p>}

            <button className="primary-button" type="submit" disabled={isSaving || !isStoreFormComplete}>
              {isSaving && <Loader2 className="spin" size={18} aria-hidden="true" />}
              Store purchase
            </button>

            {storeSuccess && <p className="form-message form-message-success">{storeSuccess}</p>}
          </form>

          <section className="panel">
            <div className="panel-heading">
              <h2>Convert Purchase</h2>
            </div>

            <form className="search-form" onSubmit={searchPurchases}>
              <label>
                Search by description
                <input
                  value={purchaseSearchDescription}
                  onChange={(event) => setPurchaseSearchDescription(event.target.value)}
                  placeholder="Fuel"
                />
              </label>

              <label>
                Search by transaction date
                <input
                  ref={purchaseSearchDateRef}
                  type="date"
                  value={purchaseSearchDate}
                  max={today}
                  onChange={(event) => setPurchaseSearchDate(event.target.value)}
                  onClick={() => openDatePicker(purchaseSearchDateRef.current)}
                  onFocus={() => openDatePicker(purchaseSearchDateRef.current)}
                />
              </label>

              {searchFeedback && <p className="form-message form-message-error">{searchFeedback}</p>}

              <button className="secondary-button" type="submit" disabled={isSearchingPurchases}>
                {isSearchingPurchases && <Loader2 className="spin" size={18} aria-hidden="true" />}
                Search transactions
              </button>
            </form>

          </section>
        </div>

        {isSearchResultsOpen && purchaseSearchResults.length > 0 && (
          <div className="modal-backdrop" role="presentation">
            <section
              className="modal search-modal"
              role="dialog"
              aria-modal="true"
              aria-labelledby="search-results-title"
              style={searchModalStyle}
            >
              <header className="modal-header">
                <h2 id="search-results-title">Search results</h2>
                <button
                  className="icon-button"
                  type="button"
                  aria-label="Close search results"
                  onClick={closeSearchResultsModal}
                >
                  <X size={20} aria-hidden="true" />
                </button>
              </header>

              <div className="modal-body">
                <div className="search-results" aria-label="Purchase search results">
                  {pagedSearchResults.map((purchase) => (
                    <div
                      className="search-result"
                      key={purchase.id}
                      data-selected={selectedPurchases.some((selected) => selected.id === purchase.id)}
                    >
                      <button
                        className="search-result-main"
                        type="button"
                        aria-pressed={selectedPurchases.some((selected) => selected.id === purchase.id)}
                        onClick={() => {
                          setSelectedPurchases((current) =>
                            current.some((selected) => selected.id === purchase.id)
                              ? current.filter((selected) => selected.id !== purchase.id)
                              : [...current, purchase]
                          );
                          setConvertedPurchases([]);
                        }}
                      >
                        <span>
                          <strong>{purchase.description}</strong>
                          <small>{purchase.transactionDate}</small>
                          <small>ID: {purchase.id}</small>
                        </span>
                        <span>${purchase.usdAmount.toFixed(2)}</span>
                      </button>
                      <div className="row-actions" aria-label={`Actions for ${purchase.description}`}>
                        <button className="small-icon-button" type="button" aria-label="Edit purchase" onClick={() => openEditModal(purchase)}>
                          <Pencil size={15} aria-hidden="true" />
                        </button>
                        <button
                          className="small-icon-button danger"
                          type="button"
                          aria-label="Delete purchase"
                          onClick={() => {
                            setPurchasePendingDelete(purchase);
                            setDeleteError("");
                          }}
                        >
                          <Trash2 size={15} aria-hidden="true" />
                        </button>
                      </div>
                    </div>
                  ))}
                  {searchPageCount > 1 && (
                    <div className="pagination" aria-label="Search results pagination">
                      <button
                        className="pagination-button"
                        type="button"
                        disabled={searchResultsPage === 1}
                        onClick={() => setSearchResultsPage((page) => Math.max(1, page - 1))}
                      >
                        Previous
                      </button>
                      <span>
                        Page {searchResultsPage} of {searchPageCount}
                      </span>
                      <button
                        className="pagination-button"
                        type="button"
                        disabled={searchResultsPage === searchPageCount}
                        onClick={() => setSearchResultsPage((page) => Math.min(searchPageCount, page + 1))}
                      >
                        Next
                      </button>
                    </div>
                  )}
                </div>

                <label>
                  <span>Treasury country <span className="required-marker">*</span></span>
                  <div className="combobox">
                    <input
                      value={countrySearch}
                      onChange={(event) => {
                        setCountrySearch(event.target.value);
                        setCountry("");
                        setIsCountryListOpen(true);
                      }}
                      onFocus={() => setIsCountryListOpen(true)}
                      onBlur={() => window.setTimeout(() => setIsCountryListOpen(false), 120)}
                      placeholder="Search countries"
                      role="combobox"
                      aria-expanded={isCountryListOpen}
                      aria-controls="treasury-country-options"
                      autoComplete="off"
                    />
                    <Search className="combobox-icon" size={18} aria-hidden="true" />
                    {isCountryListOpen && (
                      <div className="combobox-options" id="treasury-country-options" role="listbox">
                        {filteredCountries.length > 0 ? (
                          filteredCountries.map((item) => (
                            <button
                              className="combobox-option"
                              key={`${item.country}-${item.currency}`}
                              type="button"
                              role="option"
                              aria-selected={country === item.country}
                              onMouseDown={(event) => event.preventDefault()}
                              onClick={() => {
                                setCountry(item.country);
                                setCountrySearch(item.country);
                                setIsCountryListOpen(false);
                              }}
                            >
                              <span>{item.country}</span>
                              <small>{item.currency}</small>
                            </button>
                          ))
                        ) : (
                          <div className="combobox-empty">No matching Treasury country</div>
                        )}
                      </div>
                    )}
                  </div>
                </label>

                {convertError && <p className="form-message form-message-error">{convertError}</p>}

                <button className="secondary-button" type="button" onClick={convertPurchase} disabled={isConverting}>
                  {isConverting && <Loader2 className="spin" size={18} aria-hidden="true" />}
                  Convert
                </button>
              </div>
            </section>
          </div>
        )}

        {editingPurchase && (
          <div className="modal-backdrop" role="presentation">
            <form className="modal edit-modal" role="dialog" aria-modal="true" aria-labelledby="update-purchase-title" onSubmit={updatePurchase}>
              <header className="modal-header">
                <div>
                  <h2 id="update-purchase-title">Update Purchase</h2>
                  <p className="modal-subtitle modal-id">ID: {editingPurchase.id}</p>
                </div>
                <button className="icon-button" type="button" aria-label="Close update purchase" onClick={closeEditModal}>
                  <X size={20} aria-hidden="true" />
                </button>
              </header>

              <div className="modal-body">
                <label>
                  <span>Description <span className="required-marker">*</span></span>
                  <input
                    value={editDescription}
                    maxLength={50}
                    onChange={(event) => setEditDescription(event.target.value)}
                    placeholder="Fuel purchase"
                    required
                  />
                </label>

                <label>
                  <span>Transaction date <span className="required-marker">*</span></span>
                  <input
                    type="date"
                    value={editTransactionDate}
                    max={today}
                    onChange={(event) => setEditTransactionDate(event.target.value)}
                    required
                  />
                </label>

                <label>
                  <span>USD amount <span className="required-marker">*</span></span>
                  <input
                    type="number"
                    min="0.01"
                    step="any"
                    value={editAmount}
                    onChange={(event) => setEditAmount(event.target.value)}
                    onBlur={(event) => setEditAmount(formatAmountInputValue(event.target.value))}
                    placeholder="42.22"
                    required
                  />
                </label>

                {editError && <p className="form-message form-message-error">{editError}</p>}

                <button className="primary-button" type="submit" disabled={isUpdating}>
                  {isUpdating && <Loader2 className="spin" size={18} aria-hidden="true" />}
                  Update purchase
                </button>
              </div>
            </form>
          </div>
        )}

        {purchasePendingDelete && (
          <div className="modal-backdrop" role="presentation">
            <section className="modal confirm-modal" role="dialog" aria-modal="true" aria-labelledby="delete-purchase-title">
              <header className="modal-header">
                <h2 id="delete-purchase-title">Delete purchase?</h2>
                <button
                  className="icon-button"
                  type="button"
                  aria-label="Close delete confirmation"
                  onClick={() => setPurchasePendingDelete(null)}
                >
                  <X size={20} aria-hidden="true" />
                </button>
              </header>

              <div className="modal-body">
                <p className="confirm-copy">
                  Are you sure you want to delete <strong>{purchasePendingDelete.description}</strong>?
                </p>
                <p className="modal-subtitle">ID: {purchasePendingDelete.id}</p>

                {deleteError && <p className="form-message form-message-error">{deleteError}</p>}

                <div className="confirm-actions">
                  <button className="secondary-button quiet-button" type="button" onClick={() => setPurchasePendingDelete(null)}>
                    Cancel
                  </button>
                  <button className="secondary-button danger-button" type="button" onClick={() => void deletePurchase()}>
                    Confirm delete
                  </button>
                </div>
              </div>
            </section>
          </div>
        )}

        {convertedPurchases.length > 0 && (
          <div className="modal-backdrop" role="presentation">
            <section className="modal" role="dialog" aria-modal="true" aria-labelledby="converted-results-title">
              <header className="modal-header">
                <h2 className="converted-title" id="converted-results-title">Converted purchases</h2>
                <button
                  className="icon-button"
                  type="button"
                  aria-label="Close converted results"
                  onClick={clearConversionWorkflow}
                >
                  <X size={20} aria-hidden="true" />
                </button>
              </header>

              <div className="converted-list">
                {pagedConvertedPurchases.map((purchase) => (
                  <dl className="converted-item" key={purchase.id}>
                    <div>
                      <dt>Purchase ID</dt>
                      <dd>{purchase.id}</dd>
                    </div>
                    <div>
                      <dt>Description</dt>
                      <dd>{purchase.description}</dd>
                    </div>
                    <div>
                      <dt>Date</dt>
                      <dd>{purchase.transactionDate}</dd>
                    </div>
                    <div>
                      <dt>Original USD</dt>
                      <dd>${purchase.usdAmount.toFixed(2)}</dd>
                    </div>
                    <div>
                      <dt>Converted</dt>
                      <dd>
                        {purchase.convertedAmount.toFixed(2)} {purchase.currency}
                      </dd>
                    </div>
                    <div>
                      <dt>Rate</dt>
                      <dd>{purchase.exchangeRate}</dd>
                    </div>
                    <div>
                      <dt>Rate date</dt>
                      <dd>{purchase.exchangeRateDate}</dd>
                    </div>
                  </dl>
                ))}
                {convertedPageCount > 1 && (
                  <div className="pagination" aria-label="Converted results pagination">
                    <button
                      className="pagination-button"
                      type="button"
                      disabled={convertedResultsPage === 1}
                      onClick={() => setConvertedResultsPage((page) => Math.max(1, page - 1))}
                    >
                      Previous
                    </button>
                    <span>
                      Page {convertedResultsPage} of {convertedPageCount}
                    </span>
                    <button
                      className="pagination-button"
                      type="button"
                      disabled={convertedResultsPage === convertedPageCount}
                      onClick={() => setConvertedResultsPage((page) => Math.min(convertedPageCount, page + 1))}
                    >
                      Next
                    </button>
                  </div>
                )}
              </div>
            </section>
          </div>
        )}
      </section>
    </main>
  );
}

ReactDOM.createRoot(document.getElementById("root") as HTMLElement).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>
);
