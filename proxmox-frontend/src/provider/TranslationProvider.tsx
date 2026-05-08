import { IntlProvider } from "react-intl";
import { useState, useEffect, useContext, createContext } from "react";
import type { PropsWithChildren } from "react";

import enMessages from "@/i18n/messages/en.json";
import idMessages from "@/i18n/messages/id.json";

type TLanguage = {
  code: string;
  label: string;
  messages: Record<string, string>;
};

interface ITranslationProviderProps {
  currentLanguage: TLanguage;
  changeLanguage: (language: TLanguage) => void;
}

export const I18N_LANGUAGES: readonly TLanguage[] = [
  { code: "id", label: "Indonesia", messages: idMessages },
  { code: "en", label: "English", messages: enMessages }
];

export const I18N_DEFAULT_LANGUAGE = I18N_LANGUAGES[0];
const I18N_CONFIG_KEY = "i18nConfig";

const getInitialLanguage = (): TLanguage => {
  const savedCode = localStorage.getItem(I18N_CONFIG_KEY);
  return I18N_LANGUAGES.find((l) => l.code === savedCode) ?? I18N_DEFAULT_LANGUAGE;
};

const TranslationsContext = createContext<ITranslationProviderProps>({
  currentLanguage: getInitialLanguage(),
  changeLanguage: () => {}
});

export const useLanguage = () => useContext(TranslationsContext);

export const TranslationProvider = ({ children }: PropsWithChildren) => {
  const [currentLanguage, setCurrentLanguage] = useState<TLanguage>(() => getInitialLanguage());

  const changeLanguage = (language: TLanguage) => {
    localStorage.setItem(I18N_CONFIG_KEY, language.code);
    setCurrentLanguage(language);
  };

  useEffect(() => {
    document.documentElement.setAttribute("lang", currentLanguage.code);
  }, [currentLanguage]);

  return (
    <TranslationsContext.Provider value={{ currentLanguage, changeLanguage }}>
      <IntlProvider
        locale={currentLanguage.code}
        messages={currentLanguage.messages}
        defaultLocale="id"
      >
        {children}
      </IntlProvider>
    </TranslationsContext.Provider>
  );
};
